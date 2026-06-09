using System.Net.Http.Json;
using Tedu.Rag.Api.Models;

namespace Tedu.Rag.Api.Services.Llm;

public class DeepSeekChatProvider : ILlmChatProvider
{
    private readonly HttpClient _http;
    private readonly Config _cfg;

    public DeepSeekChatProvider(IHttpClientFactory f, Config cfg)
    {
        _cfg = cfg;
        _http = f.CreateClient(nameof(DeepSeekChatProvider));
        _http.BaseAddress = new Uri(cfg.DeepSeek.BaseUrl);
        if (!string.IsNullOrEmpty(cfg.DeepSeek.ApiKey))
            _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {cfg.DeepSeek.ApiKey}");
    }

    public async Task<string?> AskAsync(string system, string user, CancellationToken cancellationToken)
    {
        var body = new { model = _cfg.DeepSeek.ChatModel, system = system, prompt = user };

        var path = string.IsNullOrWhiteSpace(_cfg.DeepSeek.ChatPath) ? "api/chat" : _cfg.DeepSeek.ChatPath;

        var resp = await _http.PostAsJsonAsync(path, body, cancellationToken);
        resp.EnsureSuccessStatusCode();

        var json = await resp.Content.ReadFromJsonAsync<dynamic>(cancellationToken: cancellationToken);

        // Try a few common response shapes
        string? reply = json?.reply ?? json?.content ?? json?.message;

        return reply?.ToString();
    }
}
