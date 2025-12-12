using System.Text.Json;

namespace FileStorage.Api.Storage;

public interface IFileStore
{
    Task<StoredFileMeta> SaveAsync(IFormFile file, CancellationToken ct);
    Task<(StoredFileMeta Meta, Stream Content)> OpenReadAsync(string fileId, CancellationToken ct);
}

public sealed class LocalFileStore : IFileStore
{
    private readonly StorageOptions _options;

    public LocalFileStore(StorageOptions options)
    {
        _options = options;
        Directory.CreateDirectory(_options.BasePath);
    }

    public async Task<StoredFileMeta> SaveAsync(IFormFile file, CancellationToken ct)
    {
        var fileId = Guid.NewGuid().ToString("N");
        var ext = Path.GetExtension(file.FileName);
        var storedName = fileId + ext;

        var fullPath = Path.Combine(_options.BasePath, storedName);
        await using (var fs = File.Create(fullPath))
        {
            await file.CopyToAsync(fs, ct);
        }

        var meta = new StoredFileMeta(
            fileId,
            storedName,
            file.FileName,
            file.Length,
            DateTimeOffset.UtcNow
        );

        var metaPath = Path.Combine(_options.BasePath, fileId + ".meta.json");
        var json = JsonSerializer.Serialize(meta, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(metaPath, json, ct);

        return meta;
    }

    public async Task<(StoredFileMeta Meta, Stream Content)> OpenReadAsync(string fileId, CancellationToken ct)
    {
        var metaPath = Path.Combine(_options.BasePath, fileId + ".meta.json");
        if (!File.Exists(metaPath))
            throw new FileNotFoundException("Meta not found", metaPath);

        var metaJson = await File.ReadAllTextAsync(metaPath, ct);
        var meta = JsonSerializer.Deserialize<StoredFileMeta>(metaJson)
                   ?? throw new InvalidOperationException("Meta parse failed");

        var fullPath = Path.Combine(_options.BasePath, meta.StoredName);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("File not found", fullPath);

        var stream = File.OpenRead(fullPath);
        return (meta, stream);
    }
}
