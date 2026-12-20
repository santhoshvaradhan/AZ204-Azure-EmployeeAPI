using Azure;
using Azure.Core;
using AZ204_Azure_EmployeeAPI.Services;
using AZ204_Azure_EmployeeAPI_Tests.UnitTests.Helpers;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AZ204_Azure_EmployeeAPI_Tests.UnitTests.Services;

public sealed class BlobStorageServiceTests
{
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("folder/report.txt")]
    [InlineData("report.txt/child")]
    public async Task UploadAsync_InvalidFileName_ReturnsInvalidNameWithoutCallingBlobClients(string fileName)
    {
        var container = new StubBlobContainerClient(new StubBlobClient());
        var service = CreateService(container);
        await using var content = new MemoryStream([1, 2, 3]);

        var result = await service.UploadAsync(fileName, content, "text/plain", CancellationToken.None);

        Assert.Equal(FileOperationStatus.InvalidName, result.Status);
        Assert.Null(result.Value);
        Assert.Equal(0, container.CreateIfNotExistsCallCount);
        Assert.Equal(0, container.GetBlobClientCallCount);
    }

    [Theory]
    [InlineData("report.txt", null, "text/plain")]
    [InlineData("report.txt", "application/octet-stream", "text/plain")]
    [InlineData("report.txt", "application/pdf", "application/pdf")]
    [InlineData("report.unknown", null, "application/octet-stream")]
    public async Task UploadAsync_ValidFile_UploadsWithResolvedContentTypeAndReturnsBlobInfo(
        string fileName,
        string? providedContentType,
        string expectedContentType)
    {
        var blob = new StubBlobClient
        {
            Properties = BlobsModelFactory.BlobProperties(
                contentLength: 3,
                contentType: expectedContentType,
                lastModified: DateTimeOffset.UtcNow)
        };
        var container = new StubBlobContainerClient(blob);
        var service = CreateService(container);
        await using var content = new MemoryStream([1, 2, 3]);

        var result = await service.UploadAsync(fileName, content, providedContentType, CancellationToken.None);

        Assert.Equal(FileOperationStatus.Success, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal(3, result.Value.Size);
        Assert.Equal(expectedContentType, result.Value.ContentType);
        Assert.Equal(expectedContentType, blob.UploadOptions?.HttpHeaders.ContentType);
        Assert.Equal(new byte[] { 1, 2, 3 }, blob.UploadedContent);
        Assert.Equal(1, container.CreateIfNotExistsCallCount);
        Assert.Equal(1, container.GetBlobClientCallCount);
        Assert.Equal(ETag.All, blob.UploadOptions?.Conditions?.IfNoneMatch);
    }

    [Theory]
    [InlineData(409)]
    [InlineData(412)]
    public async Task UploadAsync_ConflictStatus_ReturnsAlreadyExists(int status)
    {
        var blob = new StubBlobClient { UploadException = new RequestFailedException(status, "conflict") };
        var service = CreateService(new StubBlobContainerClient(blob));
        await using var content = new MemoryStream([1, 2, 3]);

        var result = await service.UploadAsync("report.txt", content, "text/plain", CancellationToken.None);

        Assert.Equal(FileOperationStatus.AlreadyExists, result.Status);
        Assert.Null(result.Value);
        Assert.Equal(1, blob.UploadCount);
        Assert.Equal(0, blob.GetPropertiesCallCount);
    }

    [Fact]
    public async Task UploadAsync_UnexpectedRequestFailedException_Propagates()
    {
        var exception = new RequestFailedException(500, "server error");
        var blob = new StubBlobClient { UploadException = exception };
        var logger = new RecordingLogger<BlobStorageService>();
        var service = CreateService(new StubBlobContainerClient(blob), logger);
        await using var content = new MemoryStream([1, 2, 3]);

        var actualException = await Assert.ThrowsAsync<RequestFailedException>(
            () => service.UploadAsync("report.txt", content, "text/plain", CancellationToken.None));

        Assert.Same(exception, actualException);
        Assert.Equal(500, actualException.Status);
        Assert.Equal(1, blob.UploadCount);
        Assert.Equal(0, blob.GetPropertiesCallCount);
        var error = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, error.Level);
        Assert.Same(exception, error.Exception);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("folder/report.txt")]
    public async Task DownloadAsync_InvalidFileName_ReturnsInvalidNameWithoutNetworkAccess(string fileName)
    {
        var service = CreateService();

        var result = await service.DownloadAsync(fileName, CancellationToken.None);

        Assert.Equal(FileOperationStatus.InvalidName, result.Status);
        Assert.Null(result.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("folder/report.txt")]
    public async Task UpdateAsync_InvalidFileName_ReturnsInvalidNameWithoutNetworkAccess(string fileName)
    {
        var service = CreateService();
        await using var content = new MemoryStream([1, 2, 3]);

        var result = await service.UpdateAsync(fileName, content, "text/plain", CancellationToken.None);

        Assert.Equal(FileOperationStatus.InvalidName, result.Status);
        Assert.Null(result.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("folder/report.txt")]
    public async Task DeleteAsync_InvalidFileName_ReturnsInvalidNameWithoutNetworkAccess(string fileName)
    {
        var service = CreateService();

        var result = await service.DeleteAsync(fileName, CancellationToken.None);

        Assert.Equal(FileOperationStatus.InvalidName, result.Status);
        Assert.False(result.Value);
    }

    [Fact]
    public async Task UploadAsync_NullFileName_ReturnsInvalidNameWithoutNetworkAccess()
    {
        var container = new StubBlobContainerClient(new StubBlobClient());
        var service = CreateService(container);
        await using var content = new MemoryStream([1, 2, 3]);

        var result = await service.UploadAsync(null!, content, "text/plain", CancellationToken.None);

        Assert.Equal(FileOperationStatus.InvalidName, result.Status);
        Assert.Equal(0, container.CreateIfNotExistsCallCount);
        Assert.Equal(0, container.GetBlobClientCallCount);
    }

    [Fact]
    public async Task ListAsync_ContainerDoesNotExist_ReturnsEmptyWithoutListingBlobs()
    {
        var container = new StubBlobContainerClient(new StubBlobClient());
        var service = CreateService(container);

        var result = await service.ListAsync(CancellationToken.None);

        Assert.Empty(result);
        Assert.Equal(0, container.GetBlobsCallCount);
    }

    [Fact]
    public async Task ListAsync_ExistingContainer_ReturnsBlobMetadata()
    {
        var modified = new DateTimeOffset(2025, 2, 3, 4, 5, 6, TimeSpan.Zero);
        var item = BlobsModelFactory.BlobItem(
            "report.txt",
            properties: BlobsModelFactory.BlobItemProperties(
                accessTierInferred: false,
                contentLength: 3,
                contentType: "text/plain",
                lastModified: modified));
        var blob = new StubBlobClient();
        var container = new StubBlobContainerClient(blob, exists: true, blobs: [item]);
        var service = CreateService(container);

        var result = await service.ListAsync(CancellationToken.None);

        var info = Assert.Single(result);
        Assert.Equal("report.txt", info.FileName);
        Assert.Equal(3, info.Size);
        Assert.Equal("text/plain", info.ContentType);
        Assert.Equal(modified, info.LastModified);
        Assert.Equal("https://unit.test/employee-documents/report.txt", info.Url);
        Assert.Equal(1, container.GetBlobsCallCount);
    }

    [Fact]
    public async Task DownloadAsync_MissingBlob_ReturnsNotFound()
    {
        var blob = new StubBlobClient { DownloadException = new RequestFailedException(404, "not found") };
        var service = CreateService(new StubBlobContainerClient(blob));

        var result = await service.DownloadAsync("missing.txt", CancellationToken.None);

        Assert.Equal(FileOperationStatus.NotFound, result.Status);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task DownloadAsync_ExistingBlob_ReturnsStreamWithResolvedContentType()
    {
        await using var content = new MemoryStream([1, 2, 3]);
        var details = BlobsModelFactory.BlobDownloadDetails(contentType: "application/octet-stream");
        var blob = new StubBlobClient
        {
            DownloadResult = BlobsModelFactory.BlobDownloadStreamingResult(content, details)
        };
        var service = CreateService(new StubBlobContainerClient(blob));

        var result = await service.DownloadAsync("report.txt", CancellationToken.None);

        Assert.Equal(FileOperationStatus.Success, result.Status);
        Assert.NotNull(result.Value);
        Assert.Same(content, result.Value.Content);
        Assert.Equal("text/plain", result.Value.ContentType);
        Assert.Equal("report.txt", result.Value.FileName);
        Assert.Equal(1, blob.DownloadCallCount);
    }

    [Fact]
    public async Task UpdateAsync_MissingBlob_ReturnsNotFoundWithoutUploading()
    {
        var blob = new StubBlobClient { ExistsResult = false };
        var service = CreateService(new StubBlobContainerClient(blob));
        await using var content = new MemoryStream([1, 2, 3]);

        var result = await service.UpdateAsync("report.txt", content, "text/plain", CancellationToken.None);

        Assert.Equal(FileOperationStatus.NotFound, result.Status);
        Assert.Null(result.Value);
        Assert.Equal(0, blob.UploadCount);
    }

    [Fact]
    public async Task UpdateAsync_ExistingBlob_UploadsContentAndReturnsMetadata()
    {
        var modified = new DateTimeOffset(2025, 2, 3, 4, 5, 6, TimeSpan.Zero);
        var blob = new StubBlobClient
        {
            ExistsResult = true,
            Properties = BlobsModelFactory.BlobProperties(
                contentLength: 3,
                contentType: "text/plain",
                lastModified: modified)
        };
        var service = CreateService(new StubBlobContainerClient(blob));
        await using var content = new MemoryStream([1, 2, 3]);

        var result = await service.UpdateAsync("report.txt", content, "text/plain", CancellationToken.None);

        Assert.Equal(FileOperationStatus.Success, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal("report.txt", result.Value.FileName);
        Assert.Equal(3, result.Value.Size);
        Assert.Equal(modified, result.Value.LastModified);
        Assert.Equal(new byte[] { 1, 2, 3 }, blob.UploadedContent);
        Assert.Equal("text/plain", blob.UploadOptions?.HttpHeaders.ContentType);
        Assert.Equal(1, blob.GetPropertiesCallCount);
    }

    [Fact]
    public async Task DeleteAsync_MissingBlob_ReturnsNotFound()
    {
        var service = CreateService(new StubBlobContainerClient(new StubBlobClient()));

        var result = await service.DeleteAsync("missing.txt", CancellationToken.None);

        Assert.Equal(FileOperationStatus.NotFound, result.Status);
        Assert.False(result.Value);
    }

    [Fact]
    public async Task DeleteAsync_ExistingBlob_ReturnsSuccess()
    {
        var blob = new StubBlobClient { DeleteResult = true };
        var service = CreateService(new StubBlobContainerClient(blob));

        var result = await service.DeleteAsync("report.txt", CancellationToken.None);

        Assert.Equal(FileOperationStatus.Success, result.Status);
        Assert.True(result.Value);
    }

    private static BlobStorageService CreateService(
        BlobContainerClient? container = null,
        ILogger<BlobStorageService>? logger = null)
    {
        var blobServiceClient = container is null
            ? new BlobServiceClient("UseDevelopmentStorage=true", new BlobClientOptions())
            : new StubBlobServiceClient(container);
        var configuration = new ConfigurationBuilder().Build();
        return new BlobStorageService(
            blobServiceClient,
            configuration,
            logger ?? NullLogger<BlobStorageService>.Instance);
    }

    private sealed class StubBlobServiceClient(BlobContainerClient container) : BlobServiceClient
    {
        public override BlobContainerClient GetBlobContainerClient(string blobContainerName) => container;
    }

    private sealed class StubBlobContainerClient(
        StubBlobClient blob,
        bool exists = false,
        IReadOnlyList<BlobItem>? blobs = null) : BlobContainerClient
    {
        private readonly IReadOnlyList<BlobItem> _blobs = blobs ?? [];

        public int CreateIfNotExistsCallCount { get; private set; }
        public int GetBlobClientCallCount { get; private set; }
        public int GetBlobsCallCount { get; private set; }

        public override Task<Response<bool>> ExistsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Response.FromValue(exists, new StubResponse()));

        public override AsyncPageable<BlobItem> GetBlobsAsync(
            GetBlobsOptions options,
            CancellationToken cancellationToken = default) => GetBlobsPage();

        public override AsyncPageable<BlobItem> GetBlobsAsync(
            BlobTraits traits = BlobTraits.None,
            BlobStates states = BlobStates.None,
            string? prefix = null,
            CancellationToken cancellationToken = default) => GetBlobsPage();

        private AsyncPageable<BlobItem> GetBlobsPage()
        {
            GetBlobsCallCount++;
            return AsyncPageable<BlobItem>.FromPages(
                [Page<BlobItem>.FromValues(_blobs, null, new StubResponse())]);
        }

        public override Task<Response<BlobContainerInfo>> CreateIfNotExistsAsync(
            PublicAccessType publicAccessType = PublicAccessType.None,
            IDictionary<string, string>? metadata = null,
            BlobContainerEncryptionScopeOptions? encryptionScopeOptions = null,
            CancellationToken cancellationToken = default)
        {
            CreateIfNotExistsCallCount++;
            return Task.FromResult<Response<BlobContainerInfo>>(null!);
        }

        public override BlobClient GetBlobClient(string blobName)
        {
            GetBlobClientCallCount++;
            blob.SetIdentity(blobName);
            return blob;
        }
    }

    private sealed class StubBlobClient : BlobClient
    {
        private string _name = string.Empty;
        private Uri _uri = new("https://unit.test/employee-documents");

        public BlobProperties Properties { get; init; } = BlobsModelFactory.BlobProperties();
        public BlobUploadOptions? UploadOptions { get; private set; }
        public byte[] UploadedContent { get; private set; } = [];
        public Exception? UploadException { get; init; }
        public RequestFailedException? DownloadException { get; init; }
        public BlobDownloadStreamingResult? DownloadResult { get; init; }
        public bool ExistsResult { get; init; }
        public bool DeleteResult { get; init; }
        public int UploadCount { get; private set; }
        public int DownloadCallCount { get; private set; }
        public int GetPropertiesCallCount { get; private set; }

        public override string Name => _name;
        public override Uri Uri => _uri;

        public override Task<Response<bool>> ExistsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Response.FromValue(ExistsResult, new StubResponse()));

        public override Task<Response<BlobDownloadStreamingResult>> DownloadStreamingAsync(
            BlobDownloadOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            DownloadCallCount++;
            if (DownloadException is not null)
            {
                throw DownloadException;
            }

            return Task.FromResult(Response.FromValue(
                DownloadResult ?? throw new InvalidOperationException("No download result configured."),
                new StubResponse()));
        }

        public override Task<Response<bool>> DeleteIfExistsAsync(
            DeleteSnapshotsOption snapshotsOption = DeleteSnapshotsOption.None,
            BlobRequestConditions? conditions = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Response.FromValue(DeleteResult, new StubResponse()));

        public void SetIdentity(string name)
        {
            _name = name;
            _uri = new Uri($"https://unit.test/employee-documents/{name}");
        }

        public override async Task<Response<BlobContentInfo>> UploadAsync(
            Stream content,
            BlobUploadOptions options,
            CancellationToken cancellationToken = default)
        {
            UploadCount++;
            UploadOptions = options;
            using var uploadedContent = new MemoryStream();
            await content.CopyToAsync(uploadedContent, cancellationToken);
            UploadedContent = uploadedContent.ToArray();

            if (UploadException is not null)
            {
                throw UploadException;
            }

            return null!;
        }

        public override Task<Response<BlobProperties>> GetPropertiesAsync(
            BlobRequestConditions? conditions = null,
            CancellationToken cancellationToken = default)
        {
            GetPropertiesCallCount++;
            return Task.FromResult(Response.FromValue(Properties, new StubResponse()));
        }
    }

    private sealed class StubResponse : Response
    {
        public override int Status => 200;
        public override string ReasonPhrase => "OK";
        public override Stream? ContentStream { get; set; }
        public override string ClientRequestId { get; set; } = string.Empty;

        public override void Dispose()
        {
        }

        protected override bool ContainsHeader(string name) => false;
        protected override IEnumerable<HttpHeader> EnumerateHeaders() => [];

        protected override bool TryGetHeader(
            string name,
            [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? value)
        {
            value = string.Empty;
            return false;
        }

        protected override bool TryGetHeaderValues(
            string name,
            [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out IEnumerable<string>? values)
        {
            values = [];
            return false;
        }
    }
}
