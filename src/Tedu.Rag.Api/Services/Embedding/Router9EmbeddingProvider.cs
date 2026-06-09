using System.Net.Http.Json;
using System.Text.Json;
using Tedu.Rag.Api.Models;

namespace Tedu.Rag.Api.Services.Embedding;

public class Router9EmbeddingProvider : IEmbeddingProvider
{
    private readonly HttpClient _http;
    private readonly Config _cfg;
    private int? _dim;

    public Router9EmbeddingProvider(IHttpClientFactory f, Config cfg)
    {
        _cfg = cfg;
        _http = f.CreateClient(nameof(Router9EmbeddingProvider));
        _http.BaseAddress = new Uri(cfg.Router9.BaseUrl);

        if (!string.IsNullOrWhiteSpace(cfg.Router9.ApiKey))
        {
            _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {cfg.Router9.ApiKey}");
        }
    }

    public async Task<float[]> EmbedAsync(string text, CancellationToken ct = default)
    {
        var body = new { model = _cfg.Router9.EmbedModel, input = text };

        var path = string.IsNullOrWhiteSpace(_cfg.Router9.EmbedPath)
            ? "v1/embeddings"
            : _cfg.Router9.EmbedPath;

        var resp = await _http.PostAsJsonAsync(path, body, ct);
        resp.EnsureSuccessStatusCode();

        await using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        if (!json.RootElement.TryGetProperty("data", out var data) ||
            data.ValueKind != JsonValueKind.Array ||
            data.GetArrayLength() == 0 ||
            !data[0].TryGetProperty("embedding", out var embedding) ||
            embedding.ValueKind != JsonValueKind.Array)
        {
            return Array.Empty<float>();
        }

        var vec = embedding
            .EnumerateArray()
            .Select(x => x.GetSingle())
            .ToArray();

        _dim ??= vec.Length;

        return vec;
    }

    public async Task<int> GetDimAsync(CancellationToken ct = default)
    {
        if (_dim.HasValue) return _dim.Value;

        _ = await EmbedAsync("dimension probe", ct);

        return _dim ?? 0;
    }
}
