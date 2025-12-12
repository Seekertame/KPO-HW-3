using Antiplag.Contracts;
using FileAnalysis.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FileAnalysis.Api.Controllers;

[ApiController]
[Route("")]
public sealed class ReportsController : ControllerBase
{
    private readonly AntiplagDbContext _db;

    public ReportsController(AntiplagDbContext db)
    {
        _db = db;
    }

    [HttpGet("works/{workId:guid}/reports")]
    public async Task<ActionResult<WorkReportsResponse>> GetReports([FromRoute] Guid workId, CancellationToken ct)
    {
        var workExists = await _db.Works.AnyAsync(x => x.Id == workId, ct);
        if (!workExists) return NotFound();

        var reports = await _db.Reports
            .Where(r => r.WorkId == workId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReportDto(
                r.Id,
                r.WorkId,
                r.CreatedAt,
                r.IsPlagiarized,
                r.Reason,
                r.SimilarWorkId,
                $"/works/{r.WorkId}/wordcloud"
            ))
            .ToListAsync(ct);

        return Ok(new WorkReportsResponse(workId, reports));
    }
}
