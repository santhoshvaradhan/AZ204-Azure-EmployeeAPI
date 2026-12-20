using AZ204_Azure_EmployeeAPI.Data;
using AZ204_Azure_EmployeeAPI.Models;
using AZ204_Azure_EmployeeAPI.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace AZ204_Azure_EmployeeAPI_Tests.UnitTests.Repositories;

public sealed class EmployeeRepositoryTests
{
    [Fact]
    public async Task GetAllAsync_EmployeesExist_ReturnsAllEmployees()
    {
        await using var context = CreateContext();
        context.Employees.AddRange(CreateEmployee(1, "EMP001", "one@example.test"), CreateEmployee(2, "EMP002", "two@example.test"));
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var repository = new EmployeeRepository(context, NullLogger<EmployeeRepository>.Instance);

        var result = await repository.GetAllAsync(CancellationToken.None);

        Assert.Collection(result,
            employee => Assert.Equal("EMP001", employee.EmployeeCode),
            employee => Assert.Equal("EMP002", employee.EmployeeCode));
        Assert.All(result, employee => Assert.Equal(EntityState.Detached, context.Entry(employee).State));
    }

    [Theory]
    [InlineData(false, EntityState.Detached)]
    [InlineData(true, EntityState.Unchanged)]
    public async Task GetByIdAsync_TrackingOption_UsesRequestedTrackingState(bool trackChanges, EntityState expectedState)
    {
        await using var context = CreateContext();
        context.Employees.Add(CreateEmployee(7, "EMP007", "seven@example.test"));
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var repository = new EmployeeRepository(context, NullLogger<EmployeeRepository>.Instance);

        var result = await repository.GetByIdAsync(7, trackChanges, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(expectedState, context.Entry(result).State);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public async Task EmployeeCodeExistsAsync_ExcludedId_IsEvaluatedCorrectly(int? excludedId, bool expected)
    {
        await using var context = CreateContext();
        context.Employees.Add(CreateEmployee(1, "EMP001", "one@example.test"));
        await context.SaveChangesAsync();
        var repository = new EmployeeRepository(context, NullLogger<EmployeeRepository>.Instance);

        var result = await repository.EmployeeCodeExistsAsync("EMP001", excludedId, CancellationToken.None);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public async Task EmailExistsAsync_ExcludedId_IsEvaluatedCorrectly(int? excludedId, bool expected)
    {
        await using var context = CreateContext();
        context.Employees.Add(CreateEmployee(1, "EMP001", "taken@example.test"));
        await context.SaveChangesAsync();
        var repository = new EmployeeRepository(context, NullLogger<EmployeeRepository>.Instance);

        var result = await repository.EmailExistsAsync("taken@example.test", excludedId, CancellationToken.None);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task AddAsync_NewEmployee_AddsAndPersistsEmployee()
    {
        await using var context = CreateContext();
        var repository = new EmployeeRepository(context, NullLogger<EmployeeRepository>.Instance);
        var employee = CreateEmployee(0, "EMP009", "nine@example.test");

        await repository.AddAsync(employee, CancellationToken.None);
        Assert.Equal(EntityState.Added, context.Entry(employee).State);
        await repository.SaveChangesAsync(CancellationToken.None);

        Assert.NotEqual(0, employee.Id);
        Assert.Equal(EntityState.Unchanged, context.Entry(employee).State);
        Assert.True(await context.Employees.AnyAsync(item => item.EmployeeCode == "EMP009"));
    }

    [Fact]
    public async Task Update_ExistingAndUpdatedEmployees_CopiesUpdatedValues()
    {
        await using var context = CreateContext();
        var existing = CreateEmployee(3, "EMP003", "old@example.test");
        context.Employees.Add(existing);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        existing = await context.Employees.FindAsync(3);
        var updated = CreateEmployee(3, "EMP300", "new@example.test");
        var repository = new EmployeeRepository(context, NullLogger<EmployeeRepository>.Instance);

        repository.Update(existing!, updated);

        Assert.Equal("EMP300", existing!.EmployeeCode);
        Assert.Equal("new@example.test", existing.Email);
        Assert.Equal(EntityState.Modified, context.Entry(existing).State);
    }

    [Fact]
    public async Task Delete_ExistingEmployee_RemovesEmployeeAfterSave()
    {
        await using var context = CreateContext();
        var employee = CreateEmployee(4, "EMP004", "four@example.test");
        context.Employees.Add(employee);
        await context.SaveChangesAsync();
        var repository = new EmployeeRepository(context, NullLogger<EmployeeRepository>.Instance);

        repository.Delete(employee);
        Assert.Equal(EntityState.Deleted, context.Entry(employee).State);
        await repository.SaveChangesAsync(CancellationToken.None);

        Assert.False(await context.Employees.AnyAsync(item => item.Id == 4));
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"EmployeeRepositoryTests-{Guid.NewGuid():N}")
            .Options;
        return new ApplicationDbContext(options);
    }

    private static Employee CreateEmployee(int id, string employeeCode, string email) => new()
    {
        Id = id,
        EmployeeCode = employeeCode,
        FirstName = "Test",
        LastName = "Employee",
        Email = email,
        PhoneNumber = "555-0100",
        Department = "Engineering",
        Designation = "Engineer",
        Salary = 75000m,
        DateOfJoining = new DateTime(2024, 1, 15, 0, 0, 0, DateTimeKind.Utc),
        IsActive = true
    };
}
