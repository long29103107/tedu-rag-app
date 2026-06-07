using Microsoft.AspNetCore.Mvc;
using Tedu.Rag.Api.Models;
using Tedu.Rag.Api.Services;

namespace Tedu.Rag.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class QuaryController(RagPipeline rag) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] QueryRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
        {
            return BadRequest("Question cannot be empty.");
        }

        var answer = await rag.AskAsync(request.Question, request.TopK ,  cancellationToken);
        return Ok(new { Answer = answer });
    }
}