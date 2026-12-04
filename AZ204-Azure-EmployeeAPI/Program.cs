
using AZ204_Azure_EmployeeAPI.Data;
using AZ204_Azure_EmployeeAPI.Repositories;
using AZ204_Azure_EmployeeAPI.Services;
using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;



var builder = WebApplication.CreateBuilder(args);

//builder.Configuration.AddAzureKeyVault(
//    new Uri("https://kv-santhosh-employee.vault.azure.net/"),
//    new DefaultAzureCredential());
//builder.Configuration.AddAzureKeyVault(
//    new Uri("https://kv-santhosh-employee.vault.azure.net/"),
//    new DefaultAzureCredential());

Console.WriteLine("Key Vault Loaded");

var connectionString =
    builder.Configuration["EmployeeSqlConnectionString"];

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

//var connectionString =
//    builder.Configuration["EmployeeSqlConnectionString"]?? throw new InvalidOperationException("EmployeeSqlConnectionString is not configured.");

//builder.Services.AddDbContext<ApplicationDbContext>(options =>
//    options.UseSqlServer(
//        builder.Configuration.GetConnectionString(connectionString),
//        sql => sql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null)));


builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSingleton(x =>
{
    string? connectionString =
        builder.Configuration.GetConnectionString("BlobStorage");

    return new BlobServiceClient(connectionString);
});

builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IBlobStorageService, BlobStorageService>();



var app = builder.Build();

// Swagger is enabled in all environments to simplify Azure App Service practice.
app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
