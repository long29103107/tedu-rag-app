using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using OpenAI.Chat;
using Tedu.Rag.Api.Services.Llm;
using Tedu.Rag.Api.Services.Tools;

namespace Tedu.Rag.Api.Controllers
{
    public record ToolRagChatRequest(string Message, int? TopK, float? MinScore);

    [ApiController]
    [Route("chat")]
    public class RagChatController(
        IServiceProvider services,
        ILlmChatProvider llmChatProvider,
        SearchDocsTool search
    ) : ControllerBase
    {
        [HttpPost("assist")]
        public async Task<IActionResult> Assist(
            [FromBody] ToolRagChatRequest req,
            CancellationToken ct
        )
        {
            var chat = services.GetService<ChatClient>();
            if (chat is null)
            {
                return BadRequest(
                    "The OpenAI ChatClient is not registered. Use Provider=OpenAI for /chat/assist or call /chat/router9/assist with Provider=Router9."
                );
            }

            var searchTool = ChatTool.CreateFunctionTool(
                functionName: nameof(SearchDocsTool),
                functionDescription: "Semantic vector search over the knowledge base. Returns relevant passages for the user's query.",
                functionParameters: BinaryData.FromBytes(
                    """
                {
                  "type":"object",
                  "properties":{
                    "query":{"type":"string","description":"User question to search for"},
                    "topK":{"type":"integer","minimum":1,"maximum":20},
                    "minScore":{"type":"number","minimum":-1,"maximum":1}
                  },
                  "required":["query"],
                  "additionalProperties": false
                }
                """u8.ToArray()
                )
            );

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(
                    "You are a retrieval-augmented assistant. "
                        + $"Decide when to call {nameof(SearchDocsTool)}. "
                        + $"If the user query likely needs facts from our knowledge base, call {nameof(SearchDocsTool)} first, "
                        + "then answer ONLY using returned snippets. "
                        + "Cite passages inline with [#ordinal] and list sources at the end. "
                        + $"If {nameof(SearchDocsTool)} returns no hits, say you don't know."
                ),
                new UserChatMessage(req.Message),
            };

            var options = new ChatCompletionOptions { Tools = { searchTool } };

            List<(int Ordinal, string Source, double Score)> lastHits = new();

            bool requiresAction;
            do
            {
                requiresAction = false;
                var completionResult = await chat.CompleteChatAsync(messages, options, ct);
                var completion = completionResult.Value ?? completionResult;
                if (completion == null)
                    return BadRequest("No completion result.");

                switch (completion.FinishReason)
                {
                    case ChatFinishReason.Stop:
                        messages.Add(new AssistantChatMessage(completion));
                        var reply =
                            completion.Content != null && completion.Content.Count > 0
                                ? completion.Content[0].Text
                                : string.Empty;
                        reply += BuildCitations(lastHits);
                        return Ok(new { reply });

                    case ChatFinishReason.ToolCalls:
                        messages.Add(new AssistantChatMessage(completion));
                        if (completion.ToolCalls != null)
                        {
                            foreach (var call in completion.ToolCalls)
                                await HandleToolCall(call, req, messages, ct, lastHits);
                        }
                        requiresAction = true;
                        break;
                    default:
                        throw new NotImplementedException(completion.FinishReason.ToString());
                }
            } while (requiresAction);

            return BadRequest("Unexpected exit from chat loop.");
        }

        [HttpPost("router9/assist")]
        public async Task<IActionResult> Router9Assist(
            [FromBody] ToolRagChatRequest req,
            CancellationToken ct
        )
        {
            if (llmChatProvider is not Router9ChatProvider)
            {
                return BadRequest("Set Provider=Router9 to use /chat/router9/assist.");
            }

            string resultJson = await search.InvokeAsync(req.Message, req.TopK, req.MinScore, ct);
            var hits = ParseHits(resultJson);

            if (hits.Count == 0)
            {
                return Ok(new { reply = "I don't know." });
            }

            var system =
                "You are a retrieval-augmented assistant. "
                + "Answer ONLY using the provided search result JSON. "
                + "Cite passages inline with [#ordinal] and list sources at the end. "
                + "If the provided search result JSON has no useful answer, say you don't know.";

            var user =
                $"QUESTION:\n{req.Message}\n\n"
                + $"SEARCH_RESULT_JSON:\n{resultJson}";

            var reply = await llmChatProvider.AskAsync(system, user, ct) ?? string.Empty;
            reply += BuildCitations(hits);

            return Ok(new { reply });
        }

        private static List<(int Ordinal, string Source, double Score)> ParseHits(string resultJson)
        {
            var hits = new List<(int, string, double)>();
            try
            {
                using var resultDoc = JsonDocument.Parse(resultJson);
                hits = resultDoc
                    .RootElement.GetProperty("hits")
                    .EnumerateArray()
                    .Select(h =>
                        (
                            Ordinal: h.GetProperty("ordinal").GetInt32(),
                            Source: h.GetProperty("source").GetString() ?? "(unknown)",
                            Score: h.GetProperty("score").GetDouble()
                        )
                    )
                    .ToList();
            }
            catch
            { /* ignore parse errors */
            }
            return hits;
        }

        private static string BuildCitations(List<(int Ordinal, string Source, double Score)> hits)
        {
            if (hits.Count == 0)
                return string.Empty;
            return "\n\nSources:\n"
                + string.Join(
                    "\n",
                    hits.Select(h => $"[#{h.Ordinal}] {h.Source} (score={h.Score:0.000})")
                );
        }

        private async Task HandleToolCall(
            ChatToolCall call,
            ToolRagChatRequest req,
            List<ChatMessage> messages,
            CancellationToken ct,
            List<(int Ordinal, string Source, double Score)> lastHits
        )
        {
            switch (call.FunctionName)
            {
                case nameof(SearchDocsTool):
                    string argJson = call.FunctionArguments.ToString();
                    using (var doc = JsonDocument.Parse(argJson))
                    {
                        var root = doc.RootElement;
                        string query = root.TryGetProperty("query", out var q)
                            ? q.GetString() ?? ""
                            : "";
                        int? topK = root.TryGetProperty("topK", out var tk)
                            ? tk.GetInt32()
                            : req.TopK;
                        float? minScore = root.TryGetProperty("minScore", out var ms)
                            ? (float?)ms.GetDouble()
                            : req.MinScore;

                        string resultJson = await search.InvokeAsync(query, topK, minScore, ct);
                        lastHits.Clear();
                        lastHits.AddRange(ParseHits(resultJson));
                        messages.Add(
                            new ToolChatMessage(
                                call.Id,
                                [ChatMessageContentPart.CreateTextPart(resultJson)]
                            )
                        );
                    }
                    break;
                default:
                    messages.Add(
                        new ToolChatMessage(
                            call.Id,
                            [
                                ChatMessageContentPart.CreateTextPart(
                                    $"Unknown tool: {call.FunctionName}"
                                ),
                            ]
                        )
                    );
                    break;
            }
        }
    }
}
