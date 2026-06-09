using Microsoft.AspNetCore.Http.Features;
using OpenAI.Chat;
using OpenAI.Embeddings;
using Scalar.AspNetCore;
using Tedu.Rag.Api.Models;
using Tedu.Rag.Api.Services;
using Tedu.Rag.Api.Services.Embedding;
using Tedu.Rag.Api.Services.Llm;
using Tedu.Rag.Api.Services.Tools;
using Tedu.Rag.Api.Services.Vector;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHealthChecks();
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets<Program>(optional: true);
}

var configuration = builder.Configuration.Get<Config>() ?? new Config();
builder.Services.AddSingleton(configuration);
builder.Services.AddHttpClient();
builder.Services.AddControllers();

// Register providers
if (configuration.Provider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<ILlmChatProvider, OpenAIChatProvider>();
    builder.Services.AddSingleton(new ChatClient(configuration.OpenAI.ChatModel, configuration.OpenAI.ApiKey));
    
    builder.Services.AddSingleton<IEmbeddingProvider, OpenAIEmbeddingProvider>();
    builder.Services.AddSingleton(new EmbeddingClient(configuration.OpenAI.EmbedModel, configuration.OpenAI.ApiKey));
}
else if (configuration.Provider.Equals("DeepSeek", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<ILlmChatProvider, DeepSeekChatProvider>();
    builder.Services.AddSingleton<IEmbeddingProvider, DeepSeekEmbeddingProvider>();
}
else if (configuration.Provider.Equals("Router9", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<ILlmChatProvider, Router9ChatProvider>();
    builder.Services.AddSingleton<IEmbeddingProvider, Router9EmbeddingProvider>();
}
else
{
    builder.Services.AddSingleton<ILlmChatProvider, OllamaChatProvider>();
    builder.Services.AddSingleton<IEmbeddingProvider, OllamaEmbeddingProvider>();
}
builder.Services.AddSingleton<IQdrantClient, QdrantHttpClient>();
builder.Services.AddSingleton<RagPipeline>();
builder.Services.AddSingleton<SearchDocsTool>();
builder.Services.Configure<FormOptions>(o =>
{
    o.MultipartBodyLengthLimit = 1024 * 1024 * 200; // 200MB    
});

var app = builder.Build();
app.MapOpenApi();
app.MapScalarApiReference("/scalar");
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "Tedu RAG API v1");
});
app.UseHttpsRedirection();
app.MapHealthChecks("/health");
app.MapControllers();
app.Run();
