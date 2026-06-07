namespace Tedu.Rag.Api.Models;

public class Config
{
    public string Provider { get; set; } = "OpenAI"; // Default to OpenAI
    public OpenAIConfig OpenAi { get; set; } = new OpenAIConfig();
}

public class OpenAIConfig
{
    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = "gpt-4o-mini"; // Default model
}