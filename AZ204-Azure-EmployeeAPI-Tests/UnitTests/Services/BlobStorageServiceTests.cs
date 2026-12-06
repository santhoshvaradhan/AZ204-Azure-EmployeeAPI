using AZ204_Azure_EmployeeAPI.Services;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;

namespace AZ204_Azure_EmployeeAPI_Tests.UnitTests.Services;

public sealed class BlobStorageServiceTests
{
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("folder/report.txt")]
    [InlineData("report.txt/child")]
    public async Task UploadAsync_InvalidFileName_ReturnsInvalidNameWithoutNetworkAccess(string fileName)
    {
        var service = CreateService();
        await using var content = new MemoryStream([1, 2, 3]);

        var result = await service.UploadAsync(fileName, content, "text/plain", CancellationToken.None);

        Assert.Equal(FileOperationStatus.InvalidName, result.Status);
        Assert.Null(result.Value);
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
        var service = CreateService();
        await using var content = new MemoryStream([1, 2, 3]);

        var result = await service.UploadAsync(null!, content, "text/plain", CancellationToken.None);

        Assert.Equal(FileOperationStatus.InvalidName, result.Status);
    }

    private static BlobStorageService CreateService()
    {
        var blobServiceClient = new BlobServiceClient(
            "UseDevelopmentStorage=true",
            new BlobClientOptions());
        var configuration = new ConfigurationBuilder().Build();
        return new BlobStorageService(blobServiceClient, configuration);
    }
}
