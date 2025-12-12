using Antiplag.Contracts;
using FileStorage.Api.Models;
using FileStorage.Api.Storage;
using Microsoft.AspNetCore.Mvc;

namespace FileStorage.Api.Controllers;

[ApiController]
[Route("")]
public sealed class FilesController : ControllerBase
{
    private readonly IFileStore _store;

    public FilesController(IFileStore store)
    {
        _store = store;
    }

    [HttpPost("files")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(100_000_000)]
    public async Task<ActionResult<FileStoredDto>> Upload([FromForm] UploadFileForm form, CancellationToken ct)
    {
        var file = form.File;
        if (file is null || file.Length == 0)
            return BadRequest("File is required");

        var meta = await _store.SaveAsync(file, ct);

        return Ok(new FileStoredDto(
            meta.FileId,
            meta.OriginalName,
            meta.Size,
            meta.StoredAt
        ));
    }

    [HttpGet("files/{fileId}")]
    public async Task<IActionResult> Download([FromRoute] string fileId, CancellationToken ct)
    {
        try
        {
            var (meta, content) = await _store.OpenReadAsync(fileId, ct);
            return File(content, "application/octet-stream", meta.OriginalName);
        }
        catch (FileNotFoundException)
        {
            return NotFound();
        }
    }
}
