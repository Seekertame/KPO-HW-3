namespace FileAnalysis.Api.Services;

public sealed class AnalysisOptions
{
    public string ReportsPath { get; set; } = "data/reports";
}

public sealed class DownstreamOptions
{
    public string FileStorageBaseUrl { get; set; } = "http://localhost:5001";
}
