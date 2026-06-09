# Tedu RAG API

Tedu RAG API is an ASP.NET Core Web API targeting .NET 10. It provides a small API surface for asking questions through an LLM-backed RAG pipeline.

The current implementation includes:

- ASP.NET Core Web API on `net10.0`
- OpenAPI document generation
- Scalar API reference UI
- Health check endpoint
- LLM provider abstraction with OpenAI and Ollama implementations
- A starter RAG pipeline ready for document retrieval integration

## Prerequisites

- .NET SDK 10
- An OpenAI API key if using the `OpenAI` provider
- Ollama or another local model endpoint if extending the `Ollama` provider

Check your installed SDKs:

```powershell
dotnet --list-sdks
```

## Project Structure

```text
.
├── Tedu.RagApp.slnx
├── src
│   └── Tedu.Rag.Api
│       ├── Controllers
│       ├── Models
│       ├── Services
│       ├── Program.cs
│       └── Tedu.Rag.Api.csproj
└── README.md
```

## Configuration

The API reads configuration from `appsettings.json`, environment variables, command-line arguments, and user secrets in Development.

Default provider:

```json
{
  "Provider": "OpenAI"
}
```

For local development, store sensitive values with user secrets:

```powershell
dotnet user-secrets set "OpenAi:ApiKey" "<your-openai-api-key>" --project src/Tedu.Rag.Api
dotnet user-secrets set "OpenAi:Model" "gpt-4o-mini" --project src/Tedu.Rag.Api
```

To use the placeholder Ollama provider:

```powershell
dotnet user-secrets set "Provider" "Ollama" --project src/Tedu.Rag.Api
```

To use Router9 chat completions:

```powershell
dotnet user-secrets set "Provider" "Router9" --project src/Tedu.Rag.Api
dotnet user-secrets set "Router9:ApiKey" "<your-router9-api-key>" --project src/Tedu.Rag.Api
dotnet user-secrets set "Router9:ChatModel" "gemini-2.5-flash" --project src/Tedu.Rag.Api
```

## Run the API

From the repository root:

```powershell
dotnet run --project src/Tedu.Rag.Api
```

Development launch URLs are defined in `src/Tedu.Rag.Api/Properties/launchSettings.json`:

- HTTP: `http://localhost:5218`
- HTTPS: `https://localhost:7093`

## API Endpoints

### Health Check

```http
GET /health
```

Returns the application health status.

### Ask a Question

```http
POST /api/quary
Content-Type: application/json

{
  "question": "What is this API used for?"
}
```

Returns:

```json
{
  "answer": "..."
}
```

## OpenAPI and Scalar

OpenAPI and Scalar are available for API exploration:

- OpenAPI JSON: `/openapi/v1.json`
- Scalar UI: `/scalar`

Example development URLs:

- `http://localhost:5218/openapi/v1.json`
- `http://localhost:5218/scalar`
- `https://localhost:7093/openapi/v1.json`
- `https://localhost:7093/scalar`

## Build

Build the solution:

```powershell
dotnet build Tedu.RagApp.slnx
```

## Notes

The current RAG pipeline contains the LLM call flow and a placeholder retrieval step. The next implementation step is to add document ingestion, embeddings, and a vector store-backed retrieval service before constructing the final prompt.
