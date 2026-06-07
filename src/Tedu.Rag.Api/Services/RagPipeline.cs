using Tedu.Rag.Api.Services.Llm;

namespace Tedu.Rag.Api.Services;

public class RagPipeline(ILlmChatProvider llmChatProvider)
{
    public async Task<string> AskAsync(string question, CancellationToken cancellationToken = default)
    {
        // Step 1: Retrieve relevant documents from the vector store
        string relevantDocs = string.Empty;
        // Step 2: Construct the prompt for the LLM
        var systemPrompt = "You are a helpful assistant. Use the following documents to answer the question.";
        var userPrompt = $"{string.Join("\n", relevantDocs)}\n\nQuestion: {question}";

        // Step 3: Get the answer from the LLM
        var answer = await llmChatProvider.AskAsync(systemPrompt, userPrompt, cancellationToken);
        return answer;
    }
}