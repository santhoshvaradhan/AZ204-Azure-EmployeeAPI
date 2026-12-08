
using AZ204_Azure_EmployeeAPI.Data;
using AZ204_Azure_EmployeeAPI.Repositories;
using AZ204_Azure_EmployeeAPI.Services;
using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
var app = EmployeeApiApplication.Build(builder);
await app.RunAsync();

internal static class EmployeeApiApplication
{
    internal static WebApplication Build(
        WebApplicationBuilder builder,
        Action<ConfigurationManager, Uri>? keyVaultConfigurationLoader = null)
    {
        builder.Services.AddHealthChecks();

        Console.WriteLine("Starting Key Vault Authentication");

        var stopwatch = Stopwatch.StartNew();
        LoadKeyVaultConfiguration(builder.Configuration, keyVaultConfigurationLoader);
        stopwatch.Stop();
        Console.WriteLine($"Key Vault Authentication Completed in {stopwatch.Elapsed.TotalSeconds} seconds");

        Console.WriteLine("Key Vault Loaded Successfully");
        Console.WriteLine("Key Vault Loaded");

        var connectionString = builder.Configuration["EmployeeSqlConnectionString"]
            ?? throw new InvalidOperationException("EmployeeSqlConnectionString is not configured.");

        Console.WriteLine($"Secret Found: {!string.IsNullOrEmpty(connectionString)}");

        builder.Services.AddControllers();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
        {
            var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
            options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
        });

        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                connectionString,
                sql => sql.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null)));

        var blobStorage = builder.Configuration["Employee-BlobStorage-Connection"]
            ?? throw new InvalidOperationException("BlobStorageConnectionString is not configured.");

        builder.Services.AddSingleton(_ => new BlobServiceClient(blobStorage));

        builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        builder.Services.AddScoped<IEmployeeService, EmployeeService>();
        builder.Services.AddScoped<IBlobStorageService, BlobStorageService>();

        var app = builder.Build();

        app.MapHealthChecks("/health");
        app.UseSwagger();
        app.UseSwaggerUI();
        app.UseHttpsRedirection();
        app.UseAuthorization();
        app.MapControllers();

        return app;
    }

    internal static void LoadKeyVaultConfiguration(
        ConfigurationManager configuration,
        Action<ConfigurationManager, Uri>? keyVaultConfigurationLoader = null)
    {
        var keyVaultUri = configuration["KeyVaultUri"]
            ?? throw new InvalidOperationException("KeyVaultUri is not configured.");
        var vaultUri = new Uri(keyVaultUri);

        if (keyVaultConfigurationLoader is null)
        {
            configuration.AddAzureKeyVault(vaultUri, new DefaultAzureCredential());
            return;
        }

        keyVaultConfigurationLoader(configuration, vaultUri);
    }
}
