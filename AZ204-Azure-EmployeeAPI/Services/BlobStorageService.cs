using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.AspNetCore.StaticFiles;

namespace AZ204_Azure_EmployeeAPI.Services;

public class BlobStorageService : IBlobStorageService
{
    private static readonly FileExtensionContentTypeProvider ContentTypeProvider = new();
    private readonly BlobContainerClient _container;

    public BlobStorageService(BlobServiceClient blobServiceClient, IConfiguration configuration)
    {
        var containerName = "employee-documents";
        _container = blobServiceClient.GetBlobContainerClient(containerName);
    }

    public async Task<FileOperationResult<FileInfoDto>> UploadAsync(string fileName, Stream content, string? contentType, CancellationToken cancellationToken)
    {
        if (!IsValidName(fileName))
        {
            return new(FileOperationStatus.InvalidName);
        }

        await _container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        var uniqueFileName = $"{Guid.NewGuid():N}_{DateTime.UtcNow:yyyyMMddHHmmssfff}_{fileName}";
        var blob = _container.GetBlobClient(uniqueFileName);
        var options = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = ResolveContentType(fileName, contentType) },
            Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All }
        };

        try
        {
            await blob.UploadAsync(content, options, cancellationToken);
        }
        catch (RequestFailedException ex) when (ex.Status == 409 || ex.Status == 412)
        {
            return new(FileOperationStatus.AlreadyExists);
        }

        return new(FileOperationStatus.Success, await GetInfoAsync(blob, cancellationToken));
    }

    public async Task<IReadOnlyList<FileInfoDto>> ListAsync(CancellationToken cancellationToken)
    {
        var files = new List<FileInfoDto>();
        if (!await _container.ExistsAsync(cancellationToken))
        {
            return files;
        }

        await foreach (var item in _container.GetBlobsAsync(cancellationToken: cancellationToken))
        {
            var blob = _container.GetBlobClient(item.Name);
            files.Add(new FileInfoDto(
                item.Name,
                item.Properties.ContentLength ?? 0,
                item.Properties.ContentType,
                item.Properties.LastModified,
                blob.Uri.AbsoluteUri));
        }

        return files;
    }

    public async Task<FileOperationResult<FileDownload>> DownloadAsync(string fileName, CancellationToken cancellationToken)
    {
        if (!IsValidName(fileName))
        {
            return new(FileOperationStatus.InvalidName);
        }

        try
        {
            var response = await _container.GetBlobClient(fileName).DownloadStreamingAsync(cancellationToken: cancellationToken);
            var contentType = ResolveContentType(fileName, response.Value.Details.ContentType);
            return new(FileOperationStatus.Success, new FileDownload(response.Value.Content, contentType, fileName));
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return new(FileOperationStatus.NotFound);
        }
    }

    public async Task<FileOperationResult<FileInfoDto>> UpdateAsync(string fileName, Stream content, string? contentType, CancellationToken cancellationToken)
    {
        if (!IsValidName(fileName))
        {
            return new(FileOperationStatus.InvalidName);
        }

        var blob = _container.GetBlobClient(fileName);
        if (!await blob.ExistsAsync(cancellationToken))
        {
            return new(FileOperationStatus.NotFound);
        }

        var options = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = ResolveContentType(fileName, contentType) }
        };
        await blob.UploadAsync(content, options, cancellationToken);

        return new(FileOperationStatus.Success, await GetInfoAsync(blob, cancellationToken));
    }

    public async Task<FileOperationResult<bool>> DeleteAsync(string fileName, CancellationToken cancellationToken)
    {
        if (!IsValidName(fileName))
        {
            return new(FileOperationStatus.InvalidName);
        }

        var deleted = await _container.GetBlobClient(fileName).DeleteIfExistsAsync(cancellationToken: cancellationToken);
        return deleted.Value
            ? new(FileOperationStatus.Success, true)
            : new(FileOperationStatus.NotFound);
    }

    private static async Task<FileInfoDto> GetInfoAsync(BlobClient blob, CancellationToken cancellationToken)
    {
        var props = (await blob.GetPropertiesAsync(cancellationToken: cancellationToken)).Value;
        return new FileInfoDto(blob.Name, props.ContentLength, props.ContentType, props.LastModified, blob.Uri.AbsoluteUri);
    }

    private static bool IsValidName(string? fileName) =>
        !string.IsNullOrWhiteSpace(fileName)
        && fileName == Path.GetFileName(fileName)
        && fileName.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;

    private static string ResolveContentType(string fileName, string? provided)
    {
        if (!string.IsNullOrWhiteSpace(provided) && provided != "application/octet-stream")
        {
            return provided;
        }

        return ContentTypeProvider.TryGetContentType(fileName, out var type) ? type : "application/octet-stream";
    }
}
