using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Logging;

namespace AZ204_Azure_EmployeeAPI.Services;

public class BlobStorageService : IBlobStorageService
{
    private static readonly FileExtensionContentTypeProvider ContentTypeProvider = new();
    private readonly BlobContainerClient _container;
    private readonly ILogger<BlobStorageService> _logger;

    public BlobStorageService(
        BlobServiceClient blobServiceClient,
        IConfiguration configuration,
        ILogger<BlobStorageService> logger)
    {
        _logger = logger;
        _container = blobServiceClient.GetBlobContainerClient("employee-documents");
    }

    public Task<FileOperationResult<FileInfoDto>> UploadAsync(
        string fileName,
        Stream content,
        string? contentType,
        CancellationToken cancellationToken) =>
        ExecuteStorageOperationAsync(
            "upload",
            cancellationToken,
            () => UploadCoreAsync(fileName, content, contentType, cancellationToken));

    public Task<IReadOnlyList<FileInfoDto>> ListAsync(CancellationToken cancellationToken) =>
        ExecuteStorageOperationAsync("list", cancellationToken, () => ListCoreAsync(cancellationToken));

    public Task<FileOperationResult<FileDownload>> DownloadAsync(
        string fileName,
        CancellationToken cancellationToken) =>
        ExecuteStorageOperationAsync(
            "download",
            cancellationToken,
            () => DownloadCoreAsync(fileName, cancellationToken));

    public Task<FileOperationResult<FileInfoDto>> UpdateAsync(
        string fileName,
        Stream content,
        string? contentType,
        CancellationToken cancellationToken) =>
        ExecuteStorageOperationAsync(
            "update",
            cancellationToken,
            () => UpdateCoreAsync(fileName, content, contentType, cancellationToken));

    public Task<FileOperationResult<bool>> DeleteAsync(string fileName, CancellationToken cancellationToken) =>
        ExecuteStorageOperationAsync("delete", cancellationToken, () => DeleteCoreAsync(fileName, cancellationToken));

    private async Task<FileOperationResult<FileInfoDto>> UploadCoreAsync(
        string fileName,
        Stream content,
        string? contentType,
        CancellationToken cancellationToken)
    {
        if (!IsValidName(fileName))
        {
            _logger.LogWarning("Blob upload was rejected because the file name is invalid.");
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
        catch (RequestFailedException exception) when (exception.Status is 409 or 412)
        {
            _logger.LogWarning(
                "Blob upload encountered an existing resource. StatusCode: {StatusCode}",
                exception.Status);
            return new(FileOperationStatus.AlreadyExists);
        }

        var fileInfo = await GetInfoAsync(blob, cancellationToken);
        _logger.LogInformation("Blob uploaded successfully.");
        return new(FileOperationStatus.Success, fileInfo);
    }

    private async Task<IReadOnlyList<FileInfoDto>> ListCoreAsync(CancellationToken cancellationToken)
    {
        var files = new List<FileInfoDto>();
        if (await _container.ExistsAsync(cancellationToken))
        {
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
        }

        _logger.LogInformation("Blob listing completed. FileCount: {FileCount}", files.Count);
        return files;
    }

    private async Task<FileOperationResult<FileDownload>> DownloadCoreAsync(
        string fileName,
        CancellationToken cancellationToken)
    {
        if (!IsValidName(fileName))
        {
            _logger.LogWarning("Blob download was rejected because the file name is invalid.");
            return new(FileOperationStatus.InvalidName);
        }

        try
        {
            var response = await _container.GetBlobClient(fileName).DownloadStreamingAsync(cancellationToken: cancellationToken);
            var contentType = ResolveContentType(fileName, response.Value.Details.ContentType);
            _logger.LogInformation("Blob downloaded successfully.");
            return new(FileOperationStatus.Success, new FileDownload(response.Value.Content, contentType, fileName));
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            _logger.LogWarning("Blob download requested a missing file. StatusCode: {StatusCode}", exception.Status);
            return new(FileOperationStatus.NotFound);
        }
    }

    private async Task<FileOperationResult<FileInfoDto>> UpdateCoreAsync(
        string fileName,
        Stream content,
        string? contentType,
        CancellationToken cancellationToken)
    {
        if (!IsValidName(fileName))
        {
            _logger.LogWarning("Blob update was rejected because the file name is invalid.");
            return new(FileOperationStatus.InvalidName);
        }

        var blob = _container.GetBlobClient(fileName);
        if (!await blob.ExistsAsync(cancellationToken))
        {
            _logger.LogWarning("Blob update requested a missing file.");
            return new(FileOperationStatus.NotFound);
        }

        var options = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = ResolveContentType(fileName, contentType) }
        };
        await blob.UploadAsync(content, options, cancellationToken);

        var fileInfo = await GetInfoAsync(blob, cancellationToken);
        _logger.LogInformation("Blob updated successfully.");
        return new(FileOperationStatus.Success, fileInfo);
    }

    private async Task<FileOperationResult<bool>> DeleteCoreAsync(
        string fileName,
        CancellationToken cancellationToken)
    {
        if (!IsValidName(fileName))
        {
            _logger.LogWarning("Blob deletion was rejected because the file name is invalid.");
            return new(FileOperationStatus.InvalidName);
        }

        var deleted = await _container.GetBlobClient(fileName).DeleteIfExistsAsync(cancellationToken: cancellationToken);
        if (!deleted.Value)
        {
            _logger.LogWarning("Blob deletion requested a missing file.");
            return new(FileOperationStatus.NotFound);
        }

        _logger.LogInformation("Blob deleted successfully.");
        return new(FileOperationStatus.Success, true);
    }

    private async Task<T> ExecuteStorageOperationAsync<T>(
        string operation,
        CancellationToken cancellationToken,
        Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Blob Storage operation failed. Operation: {Operation}",
                operation);
            throw;
        }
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
