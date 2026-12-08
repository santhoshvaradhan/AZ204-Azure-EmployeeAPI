using AZ204_Azure_EmployeeAPI.Controllers;
using AZ204_Azure_EmployeeAPI.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AZ204_Azure_EmployeeAPI_Tests.UnitTests.Controllers;

public sealed class FilesControllerTests
{
    private const int MaximumFileSizeBytes = 5 * 1024 * 1024;

    [Fact]
    public async Task Upload_ValidFile_ReturnsCreatedAtDownload()
    {
        // Arrange
        var bytes = new byte[] { 0x41, 0x00, 0x42, 0xFF };
        var file = CreateFile(bytes, Path.Combine("client", "report.txt"), "application/octet-stream");
        var expected = CreateInfo("report.txt", bytes.Length, "application/octet-stream");
        var service = new BlobStorageServiceFake { UploadResult = new(FileOperationStatus.Success, expected) };
        var controller = new FilesController(service);
        var cancellationToken = new CancellationTokenSource().Token;

        // Act
        var result = await controller.Upload(file, cancellationToken);

        // Assert
        var response = Assert.IsType<CreatedAtActionResult>(result);
        Assert.Equal(201, response.StatusCode);
        Assert.Equal(nameof(FilesController.Download), response.ActionName);
        Assert.Equal(expected.FileName, response.RouteValues!["fileName"]);
        Assert.Equal(expected, Assert.IsType<FileInfoDto>(response.Value));
        var call = Assert.Single(service.UploadCalls);
        Assert.Equal("report.txt", call.FileName);
        Assert.Equal("application/octet-stream", call.ContentType);
        Assert.Equal(bytes, call.Content);
        Assert.Equal(cancellationToken, call.CancellationToken);
        Assert.Empty(service.UpdateCalls);
    }

    [Fact]
    public async Task Upload_NullFile_ReturnsBadRequestWithoutCallingService()
    {
        // Arrange
        var service = new BlobStorageServiceFake();
        var controller = new FilesController(service);

        // Act
        var result = await controller.Upload(null!, CancellationToken.None);

        // Assert
        var response = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(400, response.StatusCode);
        Assert.Equal("A non-empty file is required.", response.Value);
        Assert.Empty(service.UploadCalls);
    }

    [Fact]
    public async Task Upload_EmptyFile_ReturnsBadRequestWithoutCallingService()
    {
        // Arrange
        var file = CreateFile(Array.Empty<byte>());
        var service = new BlobStorageServiceFake();
        var controller = new FilesController(service);

        // Act
        var result = await controller.Upload(file, CancellationToken.None);

        // Assert
        var response = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(400, response.StatusCode);
        Assert.Equal("A non-empty file is required.", response.Value);
        Assert.Empty(service.UploadCalls);
    }

    [Fact]
    public async Task Upload_OversizedFile_ReturnsBadRequestWithoutCallingService()
    {
        // Arrange
        var file = CreateFile(new byte[MaximumFileSizeBytes + 1]);
        var service = new BlobStorageServiceFake();
        var controller = new FilesController(service);

        // Act
        var result = await controller.Upload(file, CancellationToken.None);

        // Assert
        var response = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(400, response.StatusCode);
        Assert.Equal("File size must not exceed 5 MB.", response.Value);
        Assert.Empty(service.UploadCalls);
    }

    [Fact]
    public async Task Upload_AlreadyExistingFile_ReturnsConflictWithOriginalName()
    {
        // Arrange
        var file = CreateFile(new byte[] { 1, 2 }, Path.Combine("client", "report.txt"));
        var service = new BlobStorageServiceFake { UploadResult = new(FileOperationStatus.AlreadyExists) };
        var controller = new FilesController(service);

        // Act
        var result = await controller.Upload(file, CancellationToken.None);

        // Assert
        var response = Assert.IsType<ConflictObjectResult>(result);
        Assert.Equal(409, response.StatusCode);
        Assert.Equal($"File \u0027{file.FileName}\u0027 already exists.", response.Value);
        Assert.Equal("report.txt", Assert.Single(service.UploadCalls).FileName);
    }

    [Fact]
    public async Task Upload_InvalidNameFailure_ReturnsBadRequest()
    {
        // Arrange
        var file = CreateFile(new byte[] { 1 });
        var service = new BlobStorageServiceFake { UploadResult = new(FileOperationStatus.InvalidName) };
        var controller = new FilesController(service);

        // Act
        var result = await controller.Upload(file, CancellationToken.None);

        // Assert
        var response = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(400, response.StatusCode);
        Assert.Equal("Invalid file name.", response.Value);
        Assert.Single(service.UploadCalls);
    }

    [Fact]
    public async Task List_ExistingFiles_ReturnsOkWithSameFileMetadata()
    {
        // Arrange
        IReadOnlyList<FileInfoDto> files =
        [
            CreateInfo("first.txt", 4, "text/plain"),
            CreateInfo("photo.png", 128, "image/png")
        ];
        var service = new BlobStorageServiceFake { ListResult = files };
        var controller = new FilesController(service);
        var cancellationToken = new CancellationTokenSource().Token;

        // Act
        var result = await controller.List(cancellationToken);

        // Assert
        var response = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(200, response.StatusCode);
        Assert.Same(files, response.Value);
        Assert.Collection(Assert.IsType<IReadOnlyList<FileInfoDto>>(response.Value, exactMatch: false),
            file => Assert.Equal(CreateInfo("first.txt", 4, "text/plain"), file),
            file => Assert.Equal(CreateInfo("photo.png", 128, "image/png"), file));
        Assert.Equal(cancellationToken, Assert.Single(service.ListCalls));
        Assert.Empty(service.DownloadCalls);
    }

    [Fact]
    public async Task List_EmptyStorage_ReturnsOkWithEmptyCollection()
    {
        // Arrange
        IReadOnlyList<FileInfoDto> files = Array.Empty<FileInfoDto>();
        var service = new BlobStorageServiceFake { ListResult = files };
        var controller = new FilesController(service);

        // Act
        var result = await controller.List(CancellationToken.None);

        // Assert
        var response = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(200, response.StatusCode);
        Assert.Same(files, response.Value);
        Assert.Empty(Assert.IsType<IReadOnlyList<FileInfoDto>>(response.Value, exactMatch: false));
        Assert.Single(service.ListCalls);
    }

    [Fact]
    public async Task Download_ExistingFile_ReturnsFileWithContentAndMetadata()
    {
        // Arrange
        const string fileName = "archive/report.csv";
        var bytes = new byte[] { 0x31, 0x2C, 0x32, 0x0A };
        using var content = new MemoryStream(bytes);
        var service = new BlobStorageServiceFake
        {
            DownloadResult = new(FileOperationStatus.Success, new FileDownload(content, "text/csv", "report.csv"))
        };
        var controller = new FilesController(service);
        var cancellationToken = new CancellationTokenSource().Token;

        // Act
        var result = await controller.Download(fileName, cancellationToken);

        // Assert
        var response = Assert.IsType<FileStreamResult>(result);
        Assert.Same(content, response.FileStream);
        Assert.Equal("text/csv", response.ContentType);
        Assert.Equal("report.csv", response.FileDownloadName);
        using var downloaded = new MemoryStream();
        await response.FileStream.CopyToAsync(downloaded);
        Assert.Equal(bytes, downloaded.ToArray());
        var declaredSuccess = Assert.Single(typeof(FilesController).GetMethod(nameof(FilesController.Download))!
            .GetCustomAttributes(typeof(ProducesResponseTypeAttribute), true).Cast<ProducesResponseTypeAttribute>(),
            attribute => attribute.Type == typeof(FileResult));
        Assert.Equal(200, declaredSuccess.StatusCode);
        Assert.Equal((fileName, cancellationToken), Assert.Single(service.DownloadCalls));
        Assert.Empty(service.DeleteCalls);
    }

    [Fact]
    public async Task Download_MissingFile_ReturnsNotFound()
    {
        // Arrange
        const string fileName = "missing.pdf";
        var service = new BlobStorageServiceFake { DownloadResult = new(FileOperationStatus.NotFound) };
        var controller = new FilesController(service);
        var cancellationToken = CancellationToken.None;

        // Act
        var result = await controller.Download(fileName, cancellationToken);

        // Assert
        var response = Assert.IsType<NotFoundResult>(result);
        Assert.Equal(404, response.StatusCode);
        Assert.Equal((fileName, cancellationToken), Assert.Single(service.DownloadCalls));
    }

    [Fact]
    public async Task Download_InvalidName_ReturnsBadRequest()
    {
        const string fileName = "invalid\\name.txt";
        var service = new BlobStorageServiceFake { DownloadResult = new(FileOperationStatus.InvalidName) };
        var controller = new FilesController(service);

        var result = await controller.Download(fileName, CancellationToken.None);

        var response = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(400, response.StatusCode);
        Assert.Equal("Invalid file name.", response.Value);
        Assert.Equal((fileName, CancellationToken.None), Assert.Single(service.DownloadCalls));
    }

    [Fact]
    public async Task Update_ValidFile_ReturnsOkWithUpdatedMetadata()
    {
        // Arrange
        const string fileName = "archive/report.txt";
        var bytes = new byte[] { 0x52, 0x45, 0x56, 0x32 };
        var file = CreateFile(bytes, "replacement.bin", "application/octet-stream");
        var expected = CreateInfo("report.txt", bytes.Length, "application/octet-stream");
        var service = new BlobStorageServiceFake { UpdateResult = new(FileOperationStatus.Success, expected) };
        var controller = new FilesController(service);
        var cancellationToken = new CancellationTokenSource().Token;

        // Act
        var result = await controller.Update(fileName, file, cancellationToken);

        // Assert
        var response = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal(expected, Assert.IsType<FileInfoDto>(response.Value));
        var call = Assert.Single(service.UpdateCalls);
        Assert.Equal(fileName, call.FileName);
        Assert.Equal("application/octet-stream", call.ContentType);
        Assert.Equal(bytes, call.Content);
        Assert.Equal(cancellationToken, call.CancellationToken);
        Assert.Empty(service.UploadCalls);
    }

    [Fact]
    public async Task Update_NullFile_ReturnsBadRequestWithoutCallingService()
    {
        // Arrange
        var service = new BlobStorageServiceFake();
        var controller = new FilesController(service);

        // Act
        var result = await controller.Update("report.txt", null!, CancellationToken.None);

        // Assert
        var response = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(400, response.StatusCode);
        Assert.Equal("A non-empty file is required.", response.Value);
        Assert.Empty(service.UpdateCalls);
    }

    [Fact]
    public async Task Update_EmptyFile_ReturnsBadRequestWithoutCallingService()
    {
        // Arrange
        var file = CreateFile(Array.Empty<byte>());
        var service = new BlobStorageServiceFake();
        var controller = new FilesController(service);

        // Act
        var result = await controller.Update("report.txt", file, CancellationToken.None);

        // Assert
        var response = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(400, response.StatusCode);
        Assert.Equal("A non-empty file is required.", response.Value);
        Assert.Empty(service.UpdateCalls);
    }

    [Fact]
    public async Task Update_OversizedFile_ReturnsBadRequestWithoutCallingService()
    {
        // Arrange
        var file = CreateFile(new byte[MaximumFileSizeBytes + 1]);
        var service = new BlobStorageServiceFake();
        var controller = new FilesController(service);

        // Act
        var result = await controller.Update("report.txt", file, CancellationToken.None);

        // Assert
        var response = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(400, response.StatusCode);
        Assert.Equal("File size must not exceed 5 MB.", response.Value);
        Assert.Empty(service.UpdateCalls);
    }

    [Fact]
    public async Task Update_MissingStoredFile_ReturnsNotFound()
    {
        // Arrange
        const string fileName = "archive/missing.txt";
        var file = CreateFile(new byte[] { 3, 5, 8 });
        var service = new BlobStorageServiceFake { UpdateResult = new(FileOperationStatus.NotFound) };
        var controller = new FilesController(service);

        // Act
        var result = await controller.Update(fileName, file, CancellationToken.None);

        // Assert
        var response = Assert.IsType<NotFoundResult>(result);
        Assert.Equal(404, response.StatusCode);
        var call = Assert.Single(service.UpdateCalls);
        Assert.Equal(fileName, call.FileName);
        Assert.Equal(new byte[] { 3, 5, 8 }, call.Content);
    }

    [Fact]
    public async Task Update_InvalidNameFailure_ReturnsBadRequest()
    {
        // Arrange
        const string fileName = "bad-name";
        var file = CreateFile(new byte[] { 7, 9 });
        var service = new BlobStorageServiceFake { UpdateResult = new(FileOperationStatus.InvalidName) };
        var controller = new FilesController(service);

        // Act
        var result = await controller.Update(fileName, file, CancellationToken.None);

        // Assert
        var response = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(400, response.StatusCode);
        Assert.Equal("Invalid file name.", response.Value);
        Assert.Equal(fileName, Assert.Single(service.UpdateCalls).FileName);
    }

    [Fact]
    public async Task Delete_ExistingFile_ReturnsNoContent()
    {
        // Arrange
        const string fileName = "archive/report.txt";
        var service = new BlobStorageServiceFake { DeleteResult = new(FileOperationStatus.Success, true) };
        var controller = new FilesController(service);
        var cancellationToken = new CancellationTokenSource().Token;

        // Act
        var result = await controller.Delete(fileName, cancellationToken);

        // Assert
        var response = Assert.IsType<NoContentResult>(result);
        Assert.Equal(204, response.StatusCode);
        Assert.Equal((fileName, cancellationToken), Assert.Single(service.DeleteCalls));
        Assert.Empty(service.DownloadCalls);
    }

    [Fact]
    public async Task Delete_MissingFile_ReturnsNotFound()
    {
        // Arrange
        const string fileName = "missing.txt";
        var service = new BlobStorageServiceFake { DeleteResult = new(FileOperationStatus.NotFound) };
        var controller = new FilesController(service);
        var cancellationToken = CancellationToken.None;

        // Act
        var result = await controller.Delete(fileName, cancellationToken);

        // Assert
        var response = Assert.IsType<NotFoundResult>(result);
        Assert.Equal(404, response.StatusCode);
        Assert.Equal((fileName, cancellationToken), Assert.Single(service.DeleteCalls));
    }

    [Fact]
    public async Task Delete_InvalidName_ReturnsBadRequest()
    {
        const string fileName = "invalid\\name.txt";
        var service = new BlobStorageServiceFake { DeleteResult = new(FileOperationStatus.InvalidName) };
        var controller = new FilesController(service);

        var result = await controller.Delete(fileName, CancellationToken.None);

        var response = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(400, response.StatusCode);
        Assert.Equal("Invalid file name.", response.Value);
        Assert.Equal((fileName, CancellationToken.None), Assert.Single(service.DeleteCalls));
    }

    private static FormFile CreateFile(byte[] content, string fileName = "report.txt", string contentType = "text/plain") =>
        new FormFile(new MemoryStream(content), 0, content.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };

    private static FileInfoDto CreateInfo(string fileName, long size, string? contentType) =>
        new(fileName, size, contentType, new DateTimeOffset(2025, 2, 3, 4, 5, 6, TimeSpan.Zero), $"memory://files/{fileName}");

    private sealed record FileWriteCall(string FileName, string? ContentType, byte[] Content, CancellationToken CancellationToken);

    private sealed class BlobStorageServiceFake : IBlobStorageService
    {
        public FileOperationResult<FileInfoDto> UploadResult { get; set; } = new(FileOperationStatus.InvalidName);
        public IReadOnlyList<FileInfoDto> ListResult { get; set; } = Array.Empty<FileInfoDto>();
        public FileOperationResult<FileDownload> DownloadResult { get; set; } = new(FileOperationStatus.NotFound);
        public FileOperationResult<FileInfoDto> UpdateResult { get; set; } = new(FileOperationStatus.InvalidName);
        public FileOperationResult<bool> DeleteResult { get; set; } = new(FileOperationStatus.NotFound);

        public List<FileWriteCall> UploadCalls { get; } = [];
        public List<CancellationToken> ListCalls { get; } = [];
        public List<(string FileName, CancellationToken CancellationToken)> DownloadCalls { get; } = [];
        public List<FileWriteCall> UpdateCalls { get; } = [];
        public List<(string FileName, CancellationToken CancellationToken)> DeleteCalls { get; } = [];

        public async Task<FileOperationResult<FileInfoDto>> UploadAsync(
            string fileName, Stream content, string? contentType, CancellationToken cancellationToken)
        {
            UploadCalls.Add(new(fileName, contentType, await ReadContentAsync(content, cancellationToken), cancellationToken));
            return UploadResult;
        }

        public Task<IReadOnlyList<FileInfoDto>> ListAsync(CancellationToken cancellationToken)
        {
            ListCalls.Add(cancellationToken);
            return Task.FromResult(ListResult);
        }

        public Task<FileOperationResult<FileDownload>> DownloadAsync(string fileName, CancellationToken cancellationToken)
        {
            DownloadCalls.Add((fileName, cancellationToken));
            return Task.FromResult(DownloadResult);
        }

        public async Task<FileOperationResult<FileInfoDto>> UpdateAsync(
            string fileName, Stream content, string? contentType, CancellationToken cancellationToken)
        {
            UpdateCalls.Add(new(fileName, contentType, await ReadContentAsync(content, cancellationToken), cancellationToken));
            return UpdateResult;
        }

        public Task<FileOperationResult<bool>> DeleteAsync(string fileName, CancellationToken cancellationToken)
        {
            DeleteCalls.Add((fileName, cancellationToken));
            return Task.FromResult(DeleteResult);
        }

        private static async Task<byte[]> ReadContentAsync(Stream content, CancellationToken cancellationToken)
        {
            using var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, cancellationToken);
            return buffer.ToArray();
        }
    }
}
