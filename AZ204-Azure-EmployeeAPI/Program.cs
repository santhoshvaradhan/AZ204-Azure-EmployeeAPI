
using AZ204_Azure_EmployeeAPI;

var builder = WebApplication.CreateBuilder(args);
var app = EmployeeApiApplication.Build(builder);
await app.RunAsync();