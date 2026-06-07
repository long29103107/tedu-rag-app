using Microsoft.AspNetCore.Mvc;
using Tedu.Rag.Api.Models;
using Tedu.Rag.Api.Services;

namespace Tedu.Rag.Api.Controllers;

[ApiController]
[Route("query")]
public class QueryController(RagPipeline rag) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<QueryResponse>> Ask(
        [FromBody] QueryRequest req,
        CancellationToken ct
    )
    {
        if (string.IsNullOrWhiteSpace(req.Question))
            return BadRequest("Question is required.");

        var res = await rag.AskAsync(req.Question, req.TopK, ct);
        return Ok(res);
    }
}
