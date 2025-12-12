namespace FileStorage.Api.Storage;

public sealed record StoredFileMeta(
    string FileId,
    string StoredName,
    string OriginalName,
    long Size,
    DateTimeOffset StoredAt
);
