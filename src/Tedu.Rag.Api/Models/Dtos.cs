namespace Tedu.Rag.Api.Models;

public record QueryRequest(string Question, int TopK);