using AZ204_Azure_EmployeeAPI.Data;
using AZ204_Azure_EmployeeAPI.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace AZ204_Azure_EmployeeAPI_Tests.UnitTests.Data;

public sealed class ApplicationDbContextTests
{
    [Fact]
    public void OnModelCreating_ModelConfiguration_ConfiguresEmployeeMetadata()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        var employeeType = context.Model.FindEntityType(typeof(Employee));
        var salary = employeeType!.FindProperty(nameof(Employee.Salary));

        // Assert
        Assert.Equal("Employees", employeeType.GetTableName());
        Assert.Equal(nameof(Employee.Id), employeeType.FindPrimaryKey()!.Properties.Single().Name);
        Assert.Equal(18, salary!.GetPrecision());
        Assert.Equal(2, salary.GetScale());
        Assert.Equal(System.Data.ConnectionState.Closed, context.Database.GetDbConnection().State);
    }

    [Fact]
    public void OnModelCreating_SeedConfiguration_AddsConfiguredEmployees()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        var seedRows = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(Employee))!.GetSeedData();

        // Assert
        Assert.Equal(2, seedRows.Count());
        Assert.Equal(System.Data.ConnectionState.Closed, context.Database.GetDbConnection().State);
        var firstEmployee = Assert.Single(seedRows, row => (int)row[nameof(Employee.Id)]! == 1);
        var secondEmployee = Assert.Single(seedRows, row => (int)row[nameof(Employee.Id)]! == 2);
        Assert.Equal("EMP001", firstEmployee[nameof(Employee.EmployeeCode)]);
        Assert.Equal("John", firstEmployee[nameof(Employee.FirstName)]);
        Assert.Equal("john.doe@contoso.com", firstEmployee[nameof(Employee.Email)]);
        Assert.Equal(75000m, firstEmployee[nameof(Employee.Salary)]);
        Assert.Equal(new DateTime(2022, 1, 10), firstEmployee[nameof(Employee.DateOfJoining)]);
        Assert.Equal("EMP002", secondEmployee[nameof(Employee.EmployeeCode)]);
        Assert.Equal("Jane", secondEmployee[nameof(Employee.FirstName)]);
        Assert.Equal("jane.smith@contoso.com", secondEmployee[nameof(Employee.Email)]);
        Assert.Equal(82000m, secondEmployee[nameof(Employee.Salary)]);
    }

    private static ApplicationDbContext CreateContext() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=EmployeeModelTests;Integrated Security=True;TrustServerCertificate=True")
            .Options);
}
