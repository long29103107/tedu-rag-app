using System.Net.Http.Json;
using Tedu.Rag.Api.Models;

namespace Tedu.Rag.Api.Services.Embedding;

public class DeepSeekEmbeddingProvider : IEmbeddingProvider
{
    private readonly HttpClient _http;
    private readonly Config _cfg;
    private int? _dim;

    public DeepSeekEmbeddingProvider(IHttpClientFactory f, Config cfg)
    {
        _cfg = cfg;
        _http = f.CreateClient(nameof(DeepSeekEmbeddingProvider));
        _http.BaseAddress = new Uri(cfg.DeepSeek.BaseUrl);
        if (!string.IsNullOrEmpty(cfg.DeepSeek.ApiKey))
            _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {cfg.DeepSeek.ApiKey}");
    }

    public async Task<int> GetDimAsync(CancellationToken ct = default)
    {
        if (_dim.HasValue) return _dim.Value;

        _ = await EmbedAsync("dimension probe", ct);

        return _dim.Value;
    }

    public async Task<float[]> EmbedAsync(string text, CancellationToken ct = default)
    {
        var body = new { model = _cfg.DeepSeek.EmbedModel, input = text };

        var resp = await _http.PostAsJsonAsync("api/embeddings", body, ct);
        resp.EnsureSuccessStatusCode();

        var json = await resp.Content.ReadFromJsonAsync<dynamic>(cancellationToken: ct);

        var vec = ((IEnumerable<object>)json.embedding)
            .Select(o => Convert.ToSingle(o))
            .ToArray();

        _dim ??= vec.Length;

        return vec;
    }
}
