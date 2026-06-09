namespace Tedu.Rag.Api.Models;

public class Config
{
    public string Provider { get; set; } = "OpenAI"; // Default to OpenAI

    public OpenAIConfig OpenAI { set; get; } = new();

    public OllamaConfig Ollama { get; set; } = new();

    public QdrantConfig Qdrant { get; set; } = new();

    public DeepSeekConfig DeepSeek { get; set; } = new();

    public Router9Config Router9 { get; set; } = new();

    public RagConfig Rag { get; set; } = new();
}

public class Router9Config
{
    public string BaseUrl { get; set; } = "https://router9.longthedragon.site";

    public string ApiKey { get; set; } = string.Empty;

    public string ChatModel { get; set; } = "gemini-2.5-flash";

    public string EmbedModel { get; set; } = "gemini-embedding-001";

    public string ChatPath { get; set; } = "v1/chat/completions";

    public string EmbedPath { get; set; } = "v1/embeddings";
}

public class DeepSeekConfig
{
    public string BaseUrl { get; set; } = "http://localhost:8080";

    public string ApiKey { get; set; } = string.Empty;

    public string ChatModel { get; set; } = "deepseek-chat";

    public string EmbedModel { get; set; } = "deepseek-embed";

    // Path to post chat requests. e.g. "api/chat" or "router/9"
    public string ChatPath { get; set; } = "api/chat";
}

public class OpenAIConfig
{
    public string ApiKey { get; set; } = string.Empty;

    public string ChatModel { get; set; } = "gpt-4o-mini"; // Default model

    public string EmbedModel { get; set; } = "text-embedding-3-small";
}

public class OllamaConfig
{
    public string BaseUrl { get; set; } = "http://localhost:11434";

    public string EmbedModel { get; set; } = "nomic-embed-text";

    public string ChatModel { get; set; } = "llama3";
}

public class QdrantConfig
{
    public string Endpoint { get; set; } = "http://localhost:6333";

    public string Collection { get; set; } = "docs_basic";
}

public class RagConfig
{
    public int ChunkSize { get; set; } = 800;

    public int ChunkOverlap { get; set; } = 120;

    public int TopK { get; set; } = 5;
    public int MinScore { get; set; } 

}
