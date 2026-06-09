using System.Text;
using System.Text.Json;
using Tedu.Rag.Api.Models;

namespace Tedu.Rag.Api.Services.Llm;

public class Router9ChatProvider : ILlmChatProvider
{
    private readonly HttpClient _http;
    private readonly Config _cfg;

    public Router9ChatProvider(IHttpClientFactory f, Config cfg)
    {
        _cfg = cfg;
        _http = f.CreateClient(nameof(Router9ChatProvider));
        _http.BaseAddress = new Uri(cfg.Router9.BaseUrl);

        if (!string.IsNullOrWhiteSpace(cfg.Router9.ApiKey))
        {
            _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {cfg.Router9.ApiKey}");
        }
    }

    public async Task<string?> AskAsync(string system, string user, CancellationToken cancellationToken)
    {
        var body = new
        {
            model = _cfg.Router9.ChatModel,
            messages = new[]
            {
                new { role = "system", content = system },
                new { role = "user", content = user },
            },
        };

        var path = string.IsNullOrWhiteSpace(_cfg.Router9.ChatPath)
            ? "v1/chat/completions"
            : _cfg.Router9.ChatPath;

        var resp = await _http.PostAsJsonAsync(path, body, cancellationToken);
        var payload = await resp.Content.ReadAsStringAsync(cancellationToken);

        if (!resp.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Router9 chat request failed with {(int)resp.StatusCode} {resp.ReasonPhrase}: {payload}");
        }

        return ParseResponse(payload);
    }

    private static string ParseResponse(string payload)
    {
        var trimmed = payload.Trim();
        if (trimmed.Length == 0)
        {
            return string.Empty;
        }

        if (trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return ParseServerSentEvents(trimmed);
        }

        try
        {
            using var json = JsonDocument.Parse(trimmed);
            return ExtractContent(json.RootElement) ?? string.Empty;
        }
        catch (JsonException)
        {
            return trimmed;
        }
    }

    private static string ParseServerSentEvents(string payload)
    {
        var reply = new StringBuilder();

        foreach (var rawLine in payload.Split('\n'))
        {
            var line = rawLine.Trim();
            if (!line.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var data = line["data:".Length..].Trim();
            if (data.Length == 0 || data == "[DONE]")
            {
                continue;
            }

            try
            {
                using var json = JsonDocument.Parse(data);
                reply.Append(ExtractContent(json.RootElement));
            }
            catch (JsonException)
            {
                reply.Append(data);
            }
        }

        return reply.ToString();
    }

    private static string? ExtractContent(JsonElement root)
    {
        if (root.TryGetProperty("choices", out var choices) &&
            choices.ValueKind == JsonValueKind.Array &&
            choices.GetArrayLength() > 0 &&
            choices[0].TryGetProperty("message", out var message) &&
            message.TryGetProperty("content", out var messageContent))
        {
            return messageContent.GetString();
        }

        if (root.TryGetProperty("choices", out choices) &&
            choices.ValueKind == JsonValueKind.Array &&
            choices.GetArrayLength() > 0 &&
            choices[0].TryGetProperty("delta", out var delta) &&
            delta.TryGetProperty("content", out var deltaContent))
        {
            return deltaContent.GetString();
        }

        if (root.TryGetProperty("choices", out choices) &&
            choices.ValueKind == JsonValueKind.Array &&
            choices.GetArrayLength() > 0 &&
            choices[0].TryGetProperty("text", out var text))
        {
            return text.GetString();
        }

        if (root.TryGetProperty("reply", out var reply))
        {
            return reply.GetString();
        }

        if (root.TryGetProperty("content", out var content))
        {
            return content.GetString();
        }

        return null;
    }
}
