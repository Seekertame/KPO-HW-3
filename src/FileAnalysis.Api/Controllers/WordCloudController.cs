using FileAnalysis.Api.Data;
using FileAnalysis.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FileAnalysis.Api.Controllers;

[ApiController]
[Route("")]
public sealed class WordCloudController : ControllerBase
{
    private readonly AntiplagDbContext _db;
    private readonly IWordCloudService _wc;

    public WordCloudController(AntiplagDbContext db, IWordCloudService wc)
    {
        _db = db;
        _wc = wc;
    }

    [HttpGet("works/{workId:guid}/wordcloud")]
    public async Task<IActionResult> Get([FromRoute] Guid workId, CancellationToken ct)
    {
        var work = await _db.Works.FirstOrDefaultAsync(w => w.Id == workId, ct);
        if (work is null) return NotFound();

        try
        {
            var (png, ctType) = await _wc.BuildAsync(work.FileId, ct);
            return File(png, ctType);
        }
        catch (Exception ex)
        {
            return StatusCode(502, ex.Message);
        }
    }
}
