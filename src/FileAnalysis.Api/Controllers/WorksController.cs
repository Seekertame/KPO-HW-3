using Antiplag.Contracts;
using FileAnalysis.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FileAnalysis.Api.Controllers;

[ApiController]
[Route("")]
public sealed class WorksController : ControllerBase
{
    private readonly IWorkAnalyzer _analyzer;

    public WorksController(IWorkAnalyzer analyzer)
    {
        _analyzer = analyzer;
    }

    [HttpPost("works/analyze")]
    public async Task<ActionResult<AnalyzeWorkResponse>> Analyze([FromBody] AnalyzeWorkRequest req, CancellationToken ct)
    {
        try
        {
            var res = await _analyzer.AnalyzeAsync(req, ct);
            return Ok(res);
        }
        catch (InvalidOperationException ex) when (ex.Message.StartsWith("FileStorage is unavailable"))
        {
            return StatusCode(503, ex.Message);
        }
    }
}
