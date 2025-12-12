using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace ApiGateway.Models;

public sealed class SubmitWorkForm
{
    [Required]
    [FromForm(Name = "student")]
    public string Student { get; set; } = default!;

    [Required]
    [FromForm(Name = "assignment")]
    public string Assignment { get; set; } = default!;

    [Required]
    [FromForm(Name = "file")]
    public IFormFile File { get; set; } = default!;
}
