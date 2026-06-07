using Microsoft.AspNetCore.Mvc;
using Tedu.Rag.Api.Models;

namespace Tedu.Rag.Api.Controllers;

[ApiController]
[Route("health")]
public class HealthController(Config cfg) : ControllerBase
{
    [HttpGet("keys")]
    public IActionResult Keys()
    {
        bool usingOpenAI = cfg.Provider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase);
        bool hasOpenAIKey = !string.IsNullOrWhiteSpace(cfg.OpenAI.ApiKey);

        return Ok(new
        {
            Provider = cfg.Provider,
            UsingOpenAI = usingOpenAI,
            HasApiKey = usingOpenAI ? hasOpenAIKey : true,
            Hint = usingOpenAI && !hasOpenAIKey
                ? "Set OPENAI_API_KEY via User Secrets / ENV / Docker."
                : "OK"
        });
    }
}