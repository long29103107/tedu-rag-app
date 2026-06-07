using OpenAI.Chat;
using OpenAI.Embeddings;
using Scalar.AspNetCore;
using Tedu.Rag.Api.Models;
using Tedu.Rag.Api.Services;
using Tedu.Rag.Api.Services.Embedding;
using Tedu.Rag.Api.Services.Llm;
using Tedu.Rag.Api.Services.Vector;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets<Program>(optional: true);
}

var configuration = builder.Configuration.Get<Config>() ?? new Config();
builder.Services.AddSingleton(configuration);
builder.Services.AddHttpClient();

//Register Open AI
if (configuration.Provider == "OpenAI")
{
    builder.Services.AddSingleton<ILlmChatProvider, OpenAIChatProvider>();

    builder.Services.AddSingleton(
        new ChatClient(
            configuration.OpenAI.ChatModel,
            configuration.OpenAI.ApiKey));

    builder.Services.AddSingleton<IEmbeddingProvider, OpenAIEmbeddingProvider>();

    builder.Services.AddSingleton(
        new EmbeddingClient(
            configuration.OpenAI.EmbedModel,
            configuration.OpenAI.ApiKey));
}
else
{
    builder.Services.AddSingleton<ILlmChatProvider, OllamaChatProvider>();

    builder.Services.AddSingleton<IEmbeddingProvider, OllamaEmbeddingProvider>();
}
builder.Services.AddSingleton<IQdrantClient, QdrantHttpClient>();

builder.Services.AddSingleton<RagPipeline>();

var app = builder.Build();
app.MapOpenApi();
app.MapScalarApiReference("/scalar");
app.UseHttpsRedirection();
app.MapHealthChecks("/health");
app.MapControllers();
app.Run();
