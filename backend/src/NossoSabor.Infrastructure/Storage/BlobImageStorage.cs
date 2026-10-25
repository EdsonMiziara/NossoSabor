using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Options;
using NossoSabor.Application.Abstractions;

namespace NossoSabor.Infrastructure.Storage;

/// <summary>Grava as imagens no Azure Blob Storage (container com leitura pública).</summary>
internal sealed class BlobImageStorage : IImageStorage
{
    private readonly BlobContainerClient _container;
    private readonly TimeProvider _clock;

    public BlobImageStorage(IOptions<StorageOptions> options, TimeProvider clock)
    {
        _clock = clock;
        var blob = options.Value.AzureBlob;

        var service = !string.IsNullOrWhiteSpace(blob.ConnectionString)
            ? new BlobServiceClient(blob.ConnectionString)
            : new BlobServiceClient(
                blob.AccountUrl ?? throw new InvalidOperationException("Configure Storage:AzureBlob:ConnectionString ou AccountUrl."),
                new DefaultAzureCredential());

        _container = service.GetBlobContainerClient(blob.ContainerName);
    }

    public async Task<string> SaveAsync(Stream content, ImageFormat format, CancellationToken cancellationToken = default)
    {
        var blob = _container.GetBlobClient(ImageFileName.Create(format, _clock));
        await blob.UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders
            {
                ContentType = format.ContentType,
                CacheControl = "public, max-age=31536000, immutable",
            },
        }, cancellationToken);

        return blob.Uri.ToString();
    }

    public async Task DeleteAsync(string url, CancellationToken cancellationToken = default)
    {
        var containerUrl = _container.Uri.ToString().TrimEnd('/') + "/";
        if (!url.StartsWith(containerUrl, StringComparison.OrdinalIgnoreCase)) return;

        var blobName = Uri.UnescapeDataString(url[containerUrl.Length..]);
        await _container.DeleteBlobIfExistsAsync(blobName, cancellationToken: cancellationToken);
    }
}
