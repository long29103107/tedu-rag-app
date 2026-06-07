using OpenAI.Chat;
using Scalar.AspNetCore;
using Tedu.Rag.Api.Models;
using Tedu.Rag.Api.Services.Llm;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets<Program>(optional: true);
}

var configuration = builder.Configuration.Get<Config>() ?? new Config();
builder.Services.AddSingleton(configuration);

//Register Open AI
if (configuration.Provider == "OpenAI")
{
    builder.Services.AddScoped<ILlmChatProvider, OpenAiChatProvider>();
    builder.Services.AddSingleton(new ChatClient(configuration.OpenAi.Model, configuration.OpenAi.ApiKey));
}
else
{
    builder.Services.AddScoped<ILlmChatProvider, OllamaChatProvider >();
}

var app = builder.Build();
app.MapOpenApi();
app.MapScalarApiReference("/scalar");
app.UseHttpsRedirection();
app.MapHealthChecks("/health");
app.MapControllers();
app.Run();
