using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Antiplag.Contracts;
using FileAnalysis.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FileAnalysis.Api.Services;

public interface IWorkAnalyzer
{
    Task<AnalyzeWorkResponse> AnalyzeAsync(AnalyzeWorkRequest req, CancellationToken ct);
}

public sealed class WorkAnalyzer : IWorkAnalyzer
{
    private readonly AntiplagDbContext _db;
    private readonly HttpClient _fs;
    private readonly AnalysisOptions _analysisOptions;

    public WorkAnalyzer(
        AntiplagDbContext db,
        IHttpClientFactory httpFactory,
        IOptions<AnalysisOptions> analysisOptions)
    {
        _db = db;
        _fs = httpFactory.CreateClient("filestorage");
        _analysisOptions = analysisOptions.Value;

        Directory.CreateDirectory(_analysisOptions.ReportsPath);
    }

    public async Task<AnalyzeWorkResponse> AnalyzeAsync(AnalyzeWorkRequest req, CancellationToken ct)
    {
        // 1) скачать файл из FileStorage
        byte[] bytes;
        try
        {
            bytes = await _fs.GetByteArrayAsync($"/files/{req.FileId}", ct);
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException("FileStorage is unavailable: " + ex.Message, ex);
        }

        // 2) вычислить SHA256 (база для детекта одинаковых работ)
        var hash = ComputeSha256Hex(bytes);

        // 3) определить плагиат: если есть более ранняя сдача с тем же hash другим студентом
        var earliest = await _db.Works
            .Where(w => w.FileHash == hash)
            .OrderBy(w => w.SubmittedAt)
            .FirstOrDefaultAsync(ct);

        bool plag = false;
        Guid? similarWorkId = null;
        string reason = "No plagiarism detected.";

        if (earliest is not null)
        {
            if (!string.Equals(earliest.Student, req.Student, StringComparison.OrdinalIgnoreCase))
            {
                plag = true;
                similarWorkId = earliest.Id;
                reason = $"Plagiarism: identical content was submitted earlier by another student ({earliest.Student}) on {earliest.SubmittedAt:O}.";
            }
            else
            {
                reason = "Same content exists earlier but by the same student (treated as non-plagiarism).";
            }
        }

        // 4) сохранить Work в БД
        var work = new WorkSubmission
        {
            Id = Guid.NewGuid(),
            Student = req.Student,
            Assignment = req.Assignment,
            SubmittedAt = DateTimeOffset.UtcNow,
            FileId = req.FileId,
            OriginalFileName = req.OriginalFileName,
            FileHash = hash
        };

        // 5) сохранить Report в БД и на диск
        var reportId = Guid.NewGuid();
        var reportPath = Path.Combine(_analysisOptions.ReportsPath, $"{reportId:N}.json");

        var reportDto = new ReportDto(
            ReportId: reportId,
            WorkId: work.Id,
            CreatedAt: DateTimeOffset.UtcNow,
            IsPlagiarized: plag,
            Reason: reason,
            SimilarWorkId: similarWorkId,
            WordCloudEndpoint: $"/works/{work.Id}/wordcloud"
        );

        var reportEntity = new AnalysisReport
        {
            Id = reportId,
            WorkId = work.Id,
            CreatedAt = reportDto.CreatedAt,
            IsPlagiarized = reportDto.IsPlagiarized,
            Reason = reportDto.Reason,
            SimilarWorkId = reportDto.SimilarWorkId,
            ReportPath = reportPath
        };

        _db.Works.Add(work);
        _db.Reports.Add(reportEntity);
        await _db.SaveChangesAsync(ct);

        var json = JsonSerializer.Serialize(reportDto, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(reportPath, json, ct);

        return new AnalyzeWorkResponse(work.Id, reportDto);
    }

    private static string ComputeSha256Hex(byte[] data)
    {
        var hash = SHA256.HashData(data);
        var sb = new StringBuilder(hash.Length * 2);
        foreach (var b in hash)
            sb.Append(b.ToString("x2"));
        return sb.ToString();
    }
}
