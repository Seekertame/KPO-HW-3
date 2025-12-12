using Antiplag.Contracts;

namespace ApiGateway.Clients;

public interface IFileAnalysisClient
{
    Task<AnalyzeWorkResponse> AnalyzeAsync(AnalyzeWorkRequest req, CancellationToken ct);
    Task<WorkReportsResponse> GetReportsAsync(Guid workId, CancellationToken ct);
    Task<(byte[] Data, string ContentType)> GetWordCloudAsync(Guid workId, CancellationToken ct);
}
