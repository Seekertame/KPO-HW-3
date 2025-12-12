using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace FileStorage.Api.Models;

public sealed class UploadFileForm
{
    [Required]
    [FromForm(Name = "file")]
    public IFormFile File { get; set; } = default!;
}
