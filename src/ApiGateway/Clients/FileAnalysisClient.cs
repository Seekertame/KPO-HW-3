using System.Net.Http.Json;
using Antiplag.Contracts;

namespace ApiGateway.Clients;

public sealed class FileAnalysisClient : IFileAnalysisClient
{
    private readonly HttpClient _http;

    public FileAnalysisClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<AnalyzeWorkResponse> AnalyzeAsync(AnalyzeWorkRequest req, CancellationToken ct)
    {
        using var resp = await _http.PostAsJsonAsync("/works/analyze", req, ct);
        resp.EnsureSuccessStatusCode();

        var dto = await resp.Content.ReadFromJsonAsync<AnalyzeWorkResponse>(cancellationToken: ct);
        return dto ?? throw new InvalidOperationException("FileAnalysis returned empty response");
    }

    public async Task<WorkReportsResponse> GetReportsAsync(Guid workId, CancellationToken ct)
    {
        var dto = await _http.GetFromJsonAsync<WorkReportsResponse>($"/works/{workId}/reports", ct);
        return dto ?? throw new InvalidOperationException("FileAnalysis returned empty response");
    }

    public async Task<(byte[] Data, string ContentType)> GetWordCloudAsync(Guid workId, CancellationToken ct)
    {
        using var resp = await _http.GetAsync($"/works/{workId}/wordcloud", ct);
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"WordCloud failed: {(int)resp.StatusCode} {body}");
        }

        var ctType = resp.Content.Headers.ContentType?.ToString() ?? "application/octet-stream";
        var bytes = await resp.Content.ReadAsByteArrayAsync(ct);
        return (bytes, ctType);
    }
}
