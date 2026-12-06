namespace AZ204_Azure_EmployeeAPI.Services;

public enum FileOperationStatus
{
    Success,
    InvalidName,
    NotFound,
    AlreadyExists
}

public record FileInfoDto(string FileName, long Size, string? ContentType, DateTimeOffset? LastModified, string Url);

public record FileDownload(Stream Content, string ContentType, string FileName);

public record FileOperationResult<T>(FileOperationStatus Status, T? Value = default);

public interface IBlobStorageService
{
    Task<FileOperationResult<FileInfoDto>> UploadAsync(string fileName, Stream content, string? contentType, CancellationToken cancellationToken);

    Task<IReadOnlyList<FileInfoDto>> ListAsync(CancellationToken cancellationToken);

    Task<FileOperationResult<FileDownload>> DownloadAsync(string fileName, CancellationToken cancellationToken);

    Task<FileOperationResult<FileInfoDto>> UpdateAsync(string fileName, Stream content, string? contentType, CancellationToken cancellationToken);

    Task<FileOperationResult<bool>> DeleteAsync(string fileName, CancellationToken cancellationToken);
}
