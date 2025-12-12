using System.Net.Http.Headers;
using System.Net.Http.Json;
using Antiplag.Contracts;

namespace ApiGateway.Clients;

public sealed class FileStorageClient : IFileStorageClient
{
    private readonly HttpClient _http;

    public FileStorageClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<FileStoredDto> UploadAsync(IFormFile file, CancellationToken ct)
    {
        using var form = new MultipartFormDataContent();

        await using var fs = file.OpenReadStream();
        var sc = new StreamContent(fs);
        sc.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType ?? "application/octet-stream");

        form.Add(sc, "file", file.FileName);

        using var resp = await _http.PostAsync("/files", form, ct);
        resp.EnsureSuccessStatusCode();

        var dto = await resp.Content.ReadFromJsonAsync<FileStoredDto>(cancellationToken: ct);
        return dto ?? throw new InvalidOperationException("FileStorage returned empty response");
    }
}
