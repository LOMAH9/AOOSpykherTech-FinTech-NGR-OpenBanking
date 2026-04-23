using System.Text;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Configuration;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Options;

namespace AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Storage;

public interface IBlobStorageService
{
    Task WriteAuditAsync(string blobName, string content, CancellationToken cancellationToken);
    Task WriteArchiveAsync(string blobName, string content, CancellationToken cancellationToken);
    Task<string?> ReadAsync(string containerName, string blobName, CancellationToken cancellationToken);
}

public sealed class BlobStorageService : IBlobStorageService
{
    private readonly BlobServiceClient _client;
    private readonly BlobStorageOptions _options;

    public BlobStorageService(BlobServiceClient client, IOptions<BlobStorageOptions> options)
    {
        _client = client;
        _options = options.Value;
    }

    public Task WriteAuditAsync(string blobName, string content, CancellationToken cancellationToken)
        => WriteAsync(_options.AuditContainer, blobName, content, cancellationToken);

    public Task WriteArchiveAsync(string blobName, string content, CancellationToken cancellationToken)
        => WriteAsync(_options.ArchiveContainer, blobName, content, cancellationToken);

    public async Task<string?> ReadAsync(string containerName, string blobName, CancellationToken cancellationToken)
    {
        var container = _client.GetBlobContainerClient(containerName);
        var blob = container.GetBlobClient(blobName);

        try
        {
            var download = await blob.DownloadContentAsync(cancellationToken);
            return download.Value.Content.ToString();
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    private async Task WriteAsync(string containerName, string blobName, string content, CancellationToken cancellationToken)
    {
        var container = _client.GetBlobContainerClient(containerName);
        await container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);
        var blob = container.GetBlobClient(blobName);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
        await blob.UploadAsync(stream, overwrite: true, cancellationToken: cancellationToken);
    }
}
