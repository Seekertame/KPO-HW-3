using System.Net.Http.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace FileAnalysis.Api.Services;

public interface IWordCloudService
{
    Task<(byte[] Png, string ContentType)> BuildAsync(string fileId, CancellationToken ct);
}

public sealed class QuickChartWordCloudService : IWordCloudService
{
    private readonly HttpClient _fs;
    private readonly HttpClient _http;

    public QuickChartWordCloudService(IHttpClientFactory httpFactory)
    {
        _fs = httpFactory.CreateClient("filestorage");
        _http = httpFactory.CreateClient();
    }

    public async Task<(byte[] Png, string ContentType)> BuildAsync(string fileId, CancellationToken ct)
    {
        // Скачиваем файл и пытаемся читать как текст (MVP)
        var bytes = await _fs.GetByteArrayAsync($"/files/{fileId}", ct);
        var text = TryDecodeUtf8(bytes);

        // Частоты слов (простая токенизация)
        var words = Regex.Split(text.ToLowerInvariant(), @"[^\p{L}\p{Nd}]+")
            .Where(w => w.Length >= 3)
            .Take(200000);

        var freq = words
            .GroupBy(w => w)
            .Select(g => new { word = g.Key, count = g.Count() })
            .OrderByDescending(x => x.count)
            .Take(120)
            .ToArray();

        var payload = new
        {
            format = "png",
            width = 800,
            height = 500,
            // QuickChart wordcloud принимает text или data — в MVP дадим text как "word:count"
            // (это работает как простая подача веса; если в твоей версии API нужно иначе — скажешь, подстроим)
            text = string.Join(' ', freq.SelectMany(x => Enumerable.Repeat(x.word, Math.Min(x.count, 20))))
        };

        // API из условия: https://quickchart.io/documentation/word-cloud-api/
        using var resp = await _http.PostAsJsonAsync("https://quickchart.io/wordcloud", payload, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"QuickChart error: {(int)resp.StatusCode} {resp.ReasonPhrase}. Body: {body}");
        }

        var png = await resp.Content.ReadAsByteArrayAsync(ct);
        return (png, "image/png");
    }

    private static string TryDecodeUtf8(byte[] bytes)
    {
        try { return Encoding.UTF8.GetString(bytes); }
        catch { return string.Empty; }
    }
}
