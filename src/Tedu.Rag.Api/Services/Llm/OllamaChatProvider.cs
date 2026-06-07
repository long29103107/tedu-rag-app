namespace Tedu.Rag.Api.Services.Llm;

public class OllamaChatProvider : ILlmChatProvider
{
    public async Task<string?> AskAsync(string system, string user, CancellationToken cancellationToken)
    {
        return await Task.FromResult("Ollama");
    }
}