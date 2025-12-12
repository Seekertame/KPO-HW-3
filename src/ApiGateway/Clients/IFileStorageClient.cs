using Antiplag.Contracts;

namespace ApiGateway.Clients;

public interface IFileStorageClient
{
    Task<FileStoredDto> UploadAsync(IFormFile file, CancellationToken ct);
}
