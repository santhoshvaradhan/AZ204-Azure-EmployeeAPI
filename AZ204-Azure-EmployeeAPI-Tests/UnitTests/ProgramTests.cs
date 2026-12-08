using AZ204_Azure_EmployeeAPI;
using AZ204_Azure_EmployeeAPI.Data;
using AZ204_Azure_EmployeeAPI.Repositories;
using AZ204_Azure_EmployeeAPI.Services;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace AZ204_Azure_EmployeeAPI_Tests.UnitTests;

[Collection(nameof(ProgramTestsCollection))]
public sealed class ProgramTests
{
    private const string TestVaultUri = "https://vault.example.test/";
    private const string TestSqlConnectionString = "Server=localhost;Database=employee_startup_tests;Integrated Security=True;TrustServerCertificate=True";
    private const string TestBlobConnectionString = "DefaultEndpointsProtocol=https;AccountName=employeeunit;AccountKey=AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=;EndpointSuffix=core.windows.net";

    [Fact]
    public void LoadKeyVaultConfiguration_MissingUri_ThrowsInvalidOperationException()
    {
        var configuration = new ConfigurationManager();
        var loaderCalls = 0;

        var exception = Assert.Throws<InvalidOperationException>(() =>
            EmployeeApiApplication.LoadKeyVaultConfiguration(configuration, (_, _) => loaderCalls++));

        Assert.Equal("KeyVaultUri is not configured.", exception.Message);
        Assert.Equal(0, loaderCalls);
    }

    [Fact]
    public void LoadKeyVaultConfiguration_EmptyUri_ThrowsUriFormatExceptionWithoutCallingLoader()
    {
        var configuration = new ConfigurationManager
        {
            ["KeyVaultUri"] = ""
        };
        var loaderCalls = 0;

        Assert.Throws<UriFormatException>(() =>
            EmployeeApiApplication.LoadKeyVaultConfiguration(configuration, (_, _) => loaderCalls++));

        Assert.Equal(0, loaderCalls);
    }

    [Fact]
    public void LoadKeyVaultConfiguration_ValidUri_InvokesFakeLoaderAndAddsSettings()
    {
        var configuration = new ConfigurationManager
        {
            ["KeyVaultUri"] = TestVaultUri
        };
        Uri? loadedUri = null;
        var loaderCalls = 0;

        EmployeeApiApplication.LoadKeyVaultConfiguration(configuration, (config, uri) =>
        {
            loadedUri = uri;
            loaderCalls++;
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["EmployeeSqlConnectionString"] = TestSqlConnectionString,
                ["Employee-BlobStorage-Connection"] = TestBlobConnectionString
            });
        });

        Assert.Equal(new Uri(TestVaultUri), loadedUri);
        Assert.Equal(1, loaderCalls);
        Assert.Equal(TestSqlConnectionString, configuration["EmployeeSqlConnectionString"]);
        Assert.Equal(TestBlobConnectionString, configuration["Employee-BlobStorage-Connection"]);
    }

    [Fact]
    public void Build_MissingSqlConnectionString_ThrowsInvalidOperationException()
    {
        var builder = CreateBuilder();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            EmployeeApiApplication.Build(builder, (configuration, _) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Employee-BlobStorage-Connection"] = TestBlobConnectionString
                })));

        Assert.Equal("EmployeeSqlConnectionString is not configured.", exception.Message);
    }

    [Fact]
    public void Build_MissingBlobConnectionString_ThrowsInvalidOperationException()
    {
        var builder = CreateBuilder();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            EmployeeApiApplication.Build(builder, (configuration, _) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["EmployeeSqlConnectionString"] = TestSqlConnectionString
                })));

        Assert.Equal("BlobStorageConnectionString is not configured.", exception.Message);
    }

    [Fact]
    public async Task Build_ValidSettings_RegistersSqlBlobAndApplicationServices()
    {
        var app = CreateApplication();
        await using (app)
        using (var scope = app.Services.CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var blobClient = scope.ServiceProvider.GetRequiredService<BlobServiceClient>();
            var actualSqlSettings = new SqlConnectionStringBuilder(database.Database.GetConnectionString());

            Assert.Equal("localhost", actualSqlSettings.DataSource);
            Assert.Equal("employee_startup_tests", actualSqlSettings.InitialCatalog);
            Assert.True(actualSqlSettings.IntegratedSecurity);
            Assert.True(actualSqlSettings.TrustServerCertificate);
            Assert.Equal("employeeunit", blobClient.AccountName);
            Assert.IsType<EmployeeRepository>(scope.ServiceProvider.GetRequiredService<IEmployeeRepository>());
            Assert.IsType<EmployeeService>(scope.ServiceProvider.GetRequiredService<IEmployeeService>());
            Assert.IsType<BlobStorageService>(scope.ServiceProvider.GetRequiredService<IBlobStorageService>());
        }
    }

    [Fact]
    public async Task Build_EmptySqlConnectionString_LogsSecretNotFound()
    {
        var originalOutput = Console.Out;
        using var output = new StringWriter();
        Console.SetOut(output);

        try
        {
            var app = CreateApplication(sqlConnectionString: string.Empty);
            await app.DisposeAsync();
        }
        finally
        {
            Console.SetOut(originalOutput);
        }

        Assert.Contains("Secret Found: False", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Build_TestServer_HealthSwaggerAndControllerEndpointsAreAvailable()
    {
        var app = CreateApplication(useTestServer: true);
        await using (app)
        {
            await app.StartAsync();
            using var client = app.GetTestClient();

            var healthResponse = await client.GetAsync("/health");
            var healthBody = await healthResponse.Content.ReadAsStringAsync();
            var swaggerResponse = await client.GetAsync("/swagger/v1/swagger.json");
            var swaggerBody = await swaggerResponse.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, healthResponse.StatusCode);
            Assert.Equal("Healthy", healthBody);
            Assert.Equal(HttpStatusCode.OK, swaggerResponse.StatusCode);
            Assert.Contains("/api/Employees", swaggerBody, StringComparison.Ordinal);
            Assert.Contains("/api/Files", swaggerBody, StringComparison.Ordinal);

            var endpointNames = app.Services.GetRequiredService<EndpointDataSource>()
                .Endpoints
                .Select(endpoint => endpoint.DisplayName ?? string.Empty)
                .ToArray();
            Assert.Contains(endpointNames, name => name.Contains("EmployeesController", StringComparison.Ordinal));
            Assert.Contains(endpointNames, name => name.Contains("FilesController", StringComparison.Ordinal));

            using var scope = app.Services.CreateScope();
            Assert.IsType<EmployeeRepository>(scope.ServiceProvider.GetRequiredService<IEmployeeRepository>());
            Assert.IsType<EmployeeService>(scope.ServiceProvider.GetRequiredService<IEmployeeService>());
            Assert.IsType<BlobStorageService>(scope.ServiceProvider.GetRequiredService<IBlobStorageService>());
        }
    }

    private static WebApplicationBuilder CreateBuilder(bool useTestServer = false)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(EmployeeApiApplication).Assembly.GetName().Name,
            EnvironmentName = "Testing"
        });
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["KeyVaultUri"] = TestVaultUri
        });

        if (useTestServer)
        {
            builder.WebHost.UseTestServer();
        }

        return builder;
    }

    private static WebApplication CreateApplication(bool useTestServer = false, string? sqlConnectionString = null)
    {
        var builder = CreateBuilder(useTestServer);
        var settings = new Dictionary<string, string?>
        {
            ["EmployeeSqlConnectionString"] = sqlConnectionString ?? TestSqlConnectionString,
            ["Employee-BlobStorage-Connection"] = TestBlobConnectionString
        };

        return EmployeeApiApplication.Build(builder, (configuration, _) =>
            configuration.AddInMemoryCollection(settings));
    }
}

[CollectionDefinition(nameof(ProgramTestsCollection), DisableParallelization = true)]
public sealed class ProgramTestsCollection
{
}
