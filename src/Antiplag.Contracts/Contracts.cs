namespace Antiplag.Contracts;

public sealed record FileStoredDto(
    string FileId,
    string OriginalName,
    long Size,
    DateTimeOffset StoredAt
);

public sealed record AnalyzeWorkRequest(
    string Student,
    string Assignment,
    string FileId,
    string OriginalFileName
);

public sealed record ReportDto(
    Guid ReportId,
    Guid WorkId,
    DateTimeOffset CreatedAt,
    bool IsPlagiarized,
    string Reason,
    Guid? SimilarWorkId,
    string? WordCloudEndpoint
);

public sealed record AnalyzeWorkResponse(
    Guid WorkId,
    ReportDto Report
);

public sealed record WorkReportsResponse(
    Guid WorkId,
    IReadOnlyList<ReportDto> Reports
);
