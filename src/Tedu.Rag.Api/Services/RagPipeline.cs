using Tedu.Rag.Api.Models;
using Tedu.Rag.Api.Services.Embedding;
using Tedu.Rag.Api.Services.Llm;
using Tedu.Rag.Api.Services.Vector;

namespace Tedu.Rag.Api.Services;

public class RagPipeline(
    IEmbeddingProvider emb,
    Config config,
    IQdrantClient vec,
    ILlmChatProvider llmChatProvider)
{
    public async Task IngestAsync(
        IEnumerable<(string text, string? source)> chunks,
        CancellationToken ct = default)
    {
        int dim = await emb.GetDimAsync(ct);

        await vec.EnsureCollectionAsync(dim, ct);

        var list = new List<VecPoint>();

        foreach (var (text, source) in chunks)
        {
            var vec = await emb.EmbedAsync(text, ct);

            list.Add(
                new VecPoint(
                    Guid.NewGuid().ToString("N"),
                    vec,
                    text,
                    source));
        }

        await vec.UpsertAsync(list, ct);
    }

    public async Task<string> AskAsync(
        string question,
        int? topK,
        CancellationToken cancellationToken = default)
    {
        var dim = await emb.GetDimAsync(cancellationToken);

        await vec.EnsureCollectionAsync(dim, cancellationToken);

        var qvec = await emb.EmbedAsync(question, cancellationToken);

        var hits = await vec.SearchAsync(
            qvec,
            topK ?? config.Rag.TopK,
            cancellationToken);

        var context = string.Join(
            "\n---\n",
            hits.Select(h => h.Text));

        // Step 1: Retrieve relevant documents from the vector store
        string relevantDocs = string.Empty;

        // Step 2: Construct the prompt for the LLM
        var systemPrompt =
            "You are a helpful assistant. Answer ONLY from the provided CONTEXT. If not found, say you don't know. Keep answers concise. Include bullet points where useful.";

        var userPrompt =
            $"QUESTION:\n{question}\n\nCONTEXT:\n{context}";

        // Step 3: Get the answer from the LLM
        var answer = await llmChatProvider.AskAsync(
            systemPrompt,
            userPrompt,
            cancellationToken);

        return answer;
    }
}