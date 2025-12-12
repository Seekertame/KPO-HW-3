using Antiplag.Contracts;
using ApiGateway.Clients;
using ApiGateway.Models;
using Microsoft.AspNetCore.Mvc;

namespace ApiGateway.Controllers;

[ApiController]
[Route("")]
public sealed class WorksController : ControllerBase
{
    private readonly IFileStorageClient _storage;
    private readonly IFileAnalysisClient _analysis;

    public WorksController(IFileStorageClient storage, IFileAnalysisClient analysis)
    {
        _storage = storage;
        _analysis = analysis;
    }

    [HttpPost("works")]
    [RequestSizeLimit(100_000_000)]
    public async Task<ActionResult<AnalyzeWorkResponse>> Submit([FromForm] SubmitWorkForm form, CancellationToken ct)
    {
        try
        {
            var stored = await _storage.UploadAsync(form.File, ct);

            var analyzeReq = new AnalyzeWorkRequest(
                Student: form.Student,
                Assignment: form.Assignment,
                FileId: stored.FileId,
                OriginalFileName: stored.OriginalName
            );

            var analyzed = await _analysis.AnalyzeAsync(analyzeReq, ct);
            return Ok(analyzed);
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(503, "Downstream service unavailable: " + ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(502, ex.Message);
        }
    }

    [HttpGet("works/{workId:guid}/reports")]
    public async Task<ActionResult<WorkReportsResponse>> Reports([FromRoute] Guid workId, CancellationToken ct)
    {
        try
        {
            return Ok(await _analysis.GetReportsAsync(workId, ct));
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(503, "Downstream service unavailable: " + ex.Message);
        }
    }

    [HttpGet("works/{workId:guid}/wordcloud")]
    public async Task<IActionResult> WordCloud([FromRoute] Guid workId, CancellationToken ct)
    {
        try
        {
            var (data, ctType) = await _analysis.GetWordCloudAsync(workId, ct);
            return File(data, ctType);
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(503, "Downstream service unavailable: " + ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(502, ex.Message);
        }
    }
}
