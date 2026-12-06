
using AZ204_Azure_EmployeeAPI.Data;
using AZ204_Azure_EmployeeAPI.Repositories;
using AZ204_Azure_EmployeeAPI.Services;
using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();



Console.WriteLine("Starting Key Vault Authentication");

var stopwatch = Stopwatch.StartNew();
var keyVaultUri = builder.Configuration["KeyVaultUri"]
    ?? throw new InvalidOperationException("KeyVaultUri is not configured.");

builder.Configuration.AddAzureKeyVault(
    new Uri(keyVaultUri),
    new DefaultAzureCredential());

stopwatch.Stop();
Console.WriteLine($"Key Vault Authentication Completed in {stopwatch.Elapsed.TotalSeconds} seconds");

Console.WriteLine("Key Vault Loaded Successfully");

Console.WriteLine("Key Vault Loaded");

var connectionString = builder.Configuration["EmployeeSqlConnectionString"] ?? throw new InvalidOperationException("EmployeeSqlConnectionString is not configured.");


Console.WriteLine($"Secret Found: {!string.IsNullOrEmpty(connectionString)}");
// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
});

// Add database context with SQL Server provider

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        connectionString,
        sql => sql.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorNumbersToAdd: null)));


var blobstorage = builder.Configuration["Employee-BlobStorage-Connection"] ?? throw new InvalidOperationException("BlobStorageConnectionString is not configured.");

builder.Services.AddSingleton(x =>
{
    return new BlobServiceClient(blobstorage);
});

builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IBlobStorageService, BlobStorageService>();


var app = builder.Build();

app.MapHealthChecks("/health");

// Swagger is enabled in all environments to simplify Azure App Service practice.

app.UseSwagger();

app.UseSwaggerUI();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

await app.RunAsync();
