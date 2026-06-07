using Tedu.Rag.Api.Models;
using Tedu.Rag.Api.Services.Embedding;
using Tedu.Rag.Api.Services.Llm;
using Tedu.Rag.Api.Services.Vector;

namespace Tedu.Rag.Api.Services;

public class RagPipeline(
    IEmbeddingProvider embeddingProvider,
    Config config,
    IQdrantClient vectorClient,
    ILlmChatProvider llmChatProvider)
{
    public async Task IngestAsync(
        IEnumerable<(string text, string? source)> chunks,
        CancellationToken ct = default)
    {
        int dim = await embeddingProvider.GetDimAsync(ct);

        await vectorClient.EnsureCollectionAsync(dim, ct);

        var list = new List<VecPoint>();

        foreach (var (text, source) in chunks)
        {
            var vec = await embeddingProvider.EmbedAsync(text, ct);

            list.Add(
                new VecPoint(
                    Guid.NewGuid().ToString("N"),
                    vec,
                    text,
                    source));
        }

        await vectorClient.UpsertAsync(list, ct);
    }

    public async Task<QueryResponse> AskAsync(
        string question,
        int? topK,
        CancellationToken cancellationToken = default)
    {
        var dim = await embeddingProvider.GetDimAsync(cancellationToken);

        await vectorClient.EnsureCollectionAsync(dim, cancellationToken);

        var questionVector = await embeddingProvider.EmbedAsync(
            question,
            cancellationToken);

        var hits = await vectorClient.SearchAsync(
            questionVector,
            topK ?? config.Rag.TopK,
            cancellationToken);

        // Filter by minimum score
        var filteredHits = hits
            .Where(h => h.Score >= config.Rag.MinScore)
            .ToList();

        if (filteredHits.Count == 0)
        {
            return new QueryResponse(
                "Cannot find any matched context data in your knowledge base.",
                new List<QueryHit>());
        }

        // Deduplicate by text fingerprint
        var seenHits = new HashSet<string>();
        var dedupedHits = new List<VecHit>();

        foreach (var h in filteredHits)
        {
            var fp = Fingerprint(h.Text);
            if (seenHits.Contains(fp))
                continue;

            seenHits.Add(fp);
            dedupedHits.Add(h);
        }

        // Make a numbered list of context hits
        var numbered = dedupedHits.Select((h, i) => (Idx: i + 1, Hit: h)).ToList();

        // Citations like [#1] Source (score=0.987)
        var citations = string.Join(
            "\n",
            numbered.Select(x =>
                $"[#{x.Idx}] {x.Hit.Source ?? x.Hit.Id} (score={x.Hit.Score:0.000})")); 
        
        // Context blocks
        var context = string.Join(
            "\n---\n",
            numbered.Select(x => $"ID:{x.Idx}\n{x.Hit.Text}")); 
        
        // // IMPORTANT: Adjust the prompt below to fit your LLM provider's token limit.
        var systemPrompt =
            "You must answer ONLY using the CONTEXT. If not found, reply: 'I don't know'. " +
            "Cite context IDs in square brackets like [#1], [#2]. Be concise.";

        var userPrompt =
            $"QUESTION:\n{question}\n\nCONTEXT (each block has ID):\n{context}";

        // Step 3: Get the answer from the LLM
        var answer = await llmChatProvider.AskAsync(
            systemPrompt,
            userPrompt,
            cancellationToken);

        // Append sources to the answer
        answer += "\n\nSources:\n" + citations;

        var respHits = dedupedHits
            .Select(h => new QueryHit(h.Id, h.Score, h.Text, h.Source))
            .ToList();

        return new QueryResponse(answer, respHits);
    }

    static string Fingerprint(string s)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();

        var bytes = System.Text.Encoding.UTF8.GetBytes(
            s.Trim().ToLowerInvariant());

        return Convert.ToHexString(
                sha.ComputeHash(bytes))
            .Substring(0, 16);
    }
}