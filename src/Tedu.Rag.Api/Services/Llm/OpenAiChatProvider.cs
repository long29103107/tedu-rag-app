using OpenAI.Chat;

namespace Tedu.Rag.Api.Services.Llm;

public class OpenAiChatProvider(ChatClient chatClient) : ILlmChatProvider
{
    public async Task<string?> AskAsync(string system, string user, CancellationToken cancellationToken)
    {
        var messages = new List<ChatMessage>()
        {
            new SystemChatMessage(system),
            new UserChatMessage(user),
        };
        
        var completion = await chatClient.CompleteChatAsync(messages: messages, cancellationToken: cancellationToken);   
            
        return completion.Value.Content.Count > 0
            ? completion.Value.Content.First().ToString()
            : string.Empty;
    }
}