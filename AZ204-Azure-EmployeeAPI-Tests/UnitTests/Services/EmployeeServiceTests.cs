using AZ204_Azure_EmployeeAPI.Models;
using AZ204_Azure_EmployeeAPI.Repositories;
using AZ204_Azure_EmployeeAPI.Services;
using AZ204_Azure_EmployeeAPI_Tests.UnitTests.Helpers;
using Microsoft.Extensions.Logging.Abstractions;

namespace AZ204_Azure_EmployeeAPI_Tests.UnitTests.Services;

public sealed class EmployeeServiceTests
{
    [Fact]
    public async Task GetAll_RepositoryHasEmployees_ReturnsEmployees()
    {
        // Arrange
        var first = CreateEmployee(1, "EMP001", "first@example.test");
        var second = CreateEmployee(2, "EMP002", "second@example.test");
        var repository = new EmployeeRepositoryFake(first, second);
        var service = new EmployeeService(repository, NullLogger<EmployeeService>.Instance);
        var cancellationToken = new CancellationToken(canceled: true);

        // Act
        var result = await service.GetAllAsync(cancellationToken);

        // Assert
        Assert.Equal([first, second], result);
        Assert.Equal(1, repository.GetAllCallCount);
        Assert.Equal(cancellationToken, repository.GetAllCancellationToken);
    }

    [Fact]
    public async Task GetAll_RepositoryIsEmpty_ReturnsEmptyCollection()
    {
        // Arrange
        var repository = new EmployeeRepositoryFake();
        var service = new EmployeeService(repository, NullLogger<EmployeeService>.Instance);

        // Act
        var result = await service.GetAllAsync(CancellationToken.None);

        // Assert
        Assert.Empty(result);
        Assert.Equal(1, repository.GetAllCallCount);
        Assert.Empty(repository.Employees);
    }

    [Fact]
    public async Task GetAll_RepositoryThrows_LogsAndRethrowsOriginalException()
    {
        // Arrange
        var exception = new InvalidOperationException("Database query failed.");
        var repository = new EmployeeRepositoryFake { GetAllException = exception };
        var logger = new RecordingLogger<EmployeeService>();
        var service = new EmployeeService(repository, logger);

        // Act
        var actualException = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.GetAllAsync(CancellationToken.None));

        // Assert
        Assert.Same(exception, actualException);
        var error = Assert.Single(logger.Entries);
        Assert.Equal(Microsoft.Extensions.Logging.LogLevel.Error, error.Level);
        Assert.Same(exception, error.Exception);
    }

    [Fact]
    public async Task GetById_ExistingId_ReturnsEmployee()
    {
        // Arrange
        var employee = CreateEmployee(27, "EMP027", "person27@example.test");
        var repository = new EmployeeRepositoryFake(employee);
        var service = new EmployeeService(repository, NullLogger<EmployeeService>.Instance);
        var cancellationToken = new CancellationToken(canceled: true);

        // Act
        var result = await service.GetByIdAsync(27, cancellationToken);

        // Assert
        Assert.Same(employee, result);
        Assert.Single(repository.GetByIdCalls);
        Assert.Equal((27, false, cancellationToken), repository.GetByIdCalls[0]);
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsNull()
    {
        // Arrange
        var repository = new EmployeeRepositoryFake(CreateEmployee(27, "EMP027", "person27@example.test"));
        var logger = new RecordingLogger<EmployeeService>();
        var service = new EmployeeService(repository, logger);

        // Act
        var result = await service.GetByIdAsync(404, CancellationToken.None);

        // Assert
        Assert.Null(result);
        Assert.Single(repository.GetByIdCalls);
        Assert.Equal((404, false, CancellationToken.None), repository.GetByIdCalls[0]);
        var warning = Assert.Single(logger.Entries);
        Assert.Equal(Microsoft.Extensions.Logging.LogLevel.Warning, warning.Level);
        Assert.Contains("EmployeeId: 404", warning.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Create_ValidUniqueEmployee_AddsAndReturnsSuccess()
    {
        // Arrange
        var repository = new EmployeeRepositoryFake();
        var service = new EmployeeService(repository, NullLogger<EmployeeService>.Instance);
        var employee = CreateEmployee(913, "EMP913", "new@example.test");
        var cancellationToken = new CancellationToken(canceled: true);

        // Act
        var result = await service.CreateAsync(employee, cancellationToken);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Same(employee, result.Employee);
        Assert.Equal(0, employee.Id);
        Assert.Equal(1, repository.AddCallCount);
        Assert.Same(employee, repository.AddedEmployees[0]);
        Assert.Equal(cancellationToken, repository.AddedCancellationTokens[0]);
        Assert.Equal(1, repository.SaveChangesCallCount);
        Assert.Equal(cancellationToken, repository.SaveChangesCancellationToken);
        Assert.Equal([("EMP913", (int?)null, cancellationToken)], repository.EmployeeCodeChecks);
        Assert.Equal([("new@example.test", (int?)null, cancellationToken)], repository.EmailChecks);
    }

    [Fact]
    public async Task Create_DuplicateEmployeeCode_ReturnsValidationFailureWithoutMutation()
    {
        // Arrange
        var repository = new EmployeeRepositoryFake(CreateEmployee(5, "EMP005", "existing@example.test"));
        var service = new EmployeeService(repository, NullLogger<EmployeeService>.Instance);
        var employee = CreateEmployee(99, "EMP005", "different@example.test");

        // Act
        var result = await service.CreateAsync(employee, CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Null(result.Employee);
        Assert.Equal(["EmployeeCode already exists."], result.Errors[nameof(Employee.EmployeeCode)]);
        Assert.Single(repository.EmployeeCodeChecks);
        Assert.Equal(("EMP005", (int?)null, CancellationToken.None), repository.EmployeeCodeChecks[0]);
        Assert.Equal(0, repository.AddCallCount);
        Assert.Equal(0, repository.SaveChangesCallCount);
        Assert.Single(repository.Employees);
    }

    [Fact]
    public async Task Create_DuplicateEmail_ReturnsValidationFailureWithoutMutation()
    {
        // Arrange
        var repository = new EmployeeRepositoryFake(CreateEmployee(5, "EMP005", "taken@example.test"));
        var logger = new RecordingLogger<EmployeeService>();
        var service = new EmployeeService(repository, logger);
        var employee = CreateEmployee(99, "EMP099", "taken@example.test");

        // Act
        var result = await service.CreateAsync(employee, CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Null(result.Employee);
        Assert.Equal(["Email already exists."], result.Errors[nameof(Employee.Email)]);
        Assert.Single(repository.EmailChecks);
        Assert.Equal(("taken@example.test", (int?)null, CancellationToken.None), repository.EmailChecks[0]);
        Assert.Equal(0, repository.AddCallCount);
        Assert.Equal(0, repository.SaveChangesCallCount);
        var warning = Assert.Single(logger.Entries);
        Assert.Equal(Microsoft.Extensions.Logging.LogLevel.Warning, warning.Level);
        Assert.DoesNotContain("taken@example.test", warning.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Create_InvalidModelFieldsButUniqueEmployee_AddsAndReturnsSuccess()
    {
        // Arrange
        var repository = new EmployeeRepositoryFake();
        var service = new EmployeeService(repository, NullLogger<EmployeeService>.Instance);
        var employee = new Employee { EmployeeCode = "", Email = "", Salary = 0m };

        // Act
        var result = await service.CreateAsync(employee, CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Same(employee, result.Employee);
        Assert.Equal(0, employee.Id);
        Assert.Equal(1, repository.AddCallCount);
        Assert.Equal(1, repository.SaveChangesCallCount);
        Assert.Equal(CancellationToken.None, repository.SaveChangesCancellationToken);
        Assert.Equal(("", (int?)null, CancellationToken.None), Assert.Single(repository.EmployeeCodeChecks));
        Assert.Equal(("", (int?)null, CancellationToken.None), Assert.Single(repository.EmailChecks));
    }

    [Fact]
    public async Task Update_ExistingValidEmployee_UpdatesAndReturnsSuccess()
    {
        // Arrange
        const int id = 7;
        var existingEmployee = CreateEmployee(id, "EMP007", "old@example.test");
        var repository = new EmployeeRepositoryFake(existingEmployee);
        var service = new EmployeeService(repository, NullLogger<EmployeeService>.Instance);
        var updatedEmployee = CreateEmployee(999, "EMP070", "updated@example.test");
        var cancellationToken = new CancellationToken(canceled: true);

        // Act
        var result = await service.UpdateAsync(id, updatedEmployee, cancellationToken);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Same(existingEmployee, result.Employee);
        Assert.Equal("EMP070", existingEmployee.EmployeeCode);
        Assert.Equal("updated@example.test", existingEmployee.Email);
        Assert.Equal(id, updatedEmployee.Id);
        Assert.Equal((id, true, cancellationToken), Assert.Single(repository.GetByIdCalls));
        Assert.Equal(("EMP070", (int?)id, cancellationToken), Assert.Single(repository.EmployeeCodeChecks));
        Assert.Equal(("updated@example.test", (int?)id, cancellationToken), Assert.Single(repository.EmailChecks));
        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Same(existingEmployee, repository.UpdatedExistingEmployees[0]);
        Assert.Same(updatedEmployee, repository.UpdatedEmployees[0]);
        Assert.Equal(1, repository.SaveChangesCallCount);
        Assert.Equal(cancellationToken, repository.SaveChangesCancellationToken);
    }

    [Fact]
    public async Task Update_UnknownId_ReturnsNotFoundWithoutCheckingOrSaving()
    {
        // Arrange
        var repository = new EmployeeRepositoryFake();
        var service = new EmployeeService(repository, NullLogger<EmployeeService>.Instance);
        var employee = CreateEmployee(10, "EMP010", "person10@example.test");

        // Act
        var result = await service.UpdateAsync(404, employee, CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.True(result.NotFound);
        Assert.Null(result.Employee);
        Assert.Equal((404, true, CancellationToken.None), Assert.Single(repository.GetByIdCalls));
        Assert.Empty(repository.EmployeeCodeChecks);
        Assert.Empty(repository.EmailChecks);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task Update_DuplicateEmployeeCode_ReturnsValidationFailureWithoutMutation()
    {
        // Arrange
        const int id = 7;
        var target = CreateEmployee(id, "EMP007", "target@example.test");
        var conflict = CreateEmployee(8, "EMP008", "conflict@example.test");
        var repository = new EmployeeRepositoryFake(target, conflict);
        var service = new EmployeeService(repository, NullLogger<EmployeeService>.Instance);
        var update = CreateEmployee(99, "EMP008", "unique@example.test");

        // Act
        var result = await service.UpdateAsync(id, update, CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Null(result.Employee);
        Assert.Equal(["EmployeeCode already exists."], result.Errors[nameof(Employee.EmployeeCode)]);
        Assert.Equal(("EMP008", (int?)id, CancellationToken.None), Assert.Single(repository.EmployeeCodeChecks));
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, repository.SaveChangesCallCount);
        Assert.Equal("EMP007", target.EmployeeCode);
    }

    [Fact]
    public async Task Update_InvalidModelFieldsButUniqueEmployee_UpdatesAndReturnsSuccess()
    {
        // Arrange
        var existingEmployee = CreateEmployee(7, "EMP007", "existing@example.test");
        var repository = new EmployeeRepositoryFake(existingEmployee);
        var service = new EmployeeService(repository, NullLogger<EmployeeService>.Instance);
        var update = new Employee { EmployeeCode = "", Email = "", Salary = 0m };

        // Act
        var result = await service.UpdateAsync(7, update, CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Same(existingEmployee, result.Employee);
        Assert.Equal(7, update.Id);
        Assert.Equal("", existingEmployee.EmployeeCode);
        Assert.Equal("", existingEmployee.Email);
        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Equal(1, repository.SaveChangesCallCount);
        Assert.Equal(CancellationToken.None, repository.SaveChangesCancellationToken);
    }

    [Fact]
    public async Task Delete_ExistingEmployee_RemovesAndReturnsSuccess()
    {
        // Arrange
        var employee = CreateEmployee(12, "EMP012", "person12@example.test");
        var repository = new EmployeeRepositoryFake(employee);
        var service = new EmployeeService(repository, NullLogger<EmployeeService>.Instance);
        var cancellationToken = new CancellationToken(canceled: true);

        // Act
        var result = await service.DeleteAsync(12, cancellationToken);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Same(employee, result.Employee);
        Assert.Equal((12, true, cancellationToken), Assert.Single(repository.GetByIdCalls));
        Assert.Equal(1, repository.DeleteCallCount);
        Assert.Same(employee, Assert.Single(repository.DeletedEmployees));
        Assert.Empty(repository.Employees);
        Assert.Equal(1, repository.SaveChangesCallCount);
        Assert.Equal(cancellationToken, repository.SaveChangesCancellationToken);
    }

    [Fact]
    public async Task Delete_UnknownId_ReturnsNotFoundWithoutMutation()
    {
        // Arrange
        var repository = new EmployeeRepositoryFake(CreateEmployee(12, "EMP012", "person12@example.test"));
        var service = new EmployeeService(repository, NullLogger<EmployeeService>.Instance);

        // Act
        var result = await service.DeleteAsync(404, CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.True(result.NotFound);
        Assert.Null(result.Employee);
        Assert.Equal((404, true, CancellationToken.None), Assert.Single(repository.GetByIdCalls));
        Assert.Equal(0, repository.DeleteCallCount);
        Assert.Equal(0, repository.SaveChangesCallCount);
        Assert.Single(repository.Employees);
    }

    private static Employee CreateEmployee(int id, string employeeCode, string email) => new()
    {
        Id = id,
        EmployeeCode = employeeCode,
        FirstName = "Riley",
        LastName = "Morgan",
        Email = email,
        PhoneNumber = "555-0101",
        Department = "Engineering",
        Designation = "Developer",
        Salary = 85000m,
        DateOfJoining = new DateTime(2024, 1, 15),
        IsActive = true
    };

    private sealed class EmployeeRepositoryFake(params Employee[] employees) : IEmployeeRepository
    {
        public List<Employee> Employees { get; } = [.. employees];
        public Exception? GetAllException { get; init; }
        public int GetAllCallCount { get; private set; }
        public CancellationToken GetAllCancellationToken { get; private set; }
        public List<(int Id, bool TrackChanges, CancellationToken CancellationToken)> GetByIdCalls { get; } = [];
        public List<(string EmployeeCode, int? ExcludedId, CancellationToken CancellationToken)> EmployeeCodeChecks { get; } = [];
        public List<(string Email, int? ExcludedId, CancellationToken CancellationToken)> EmailChecks { get; } = [];
        public int AddCallCount { get; private set; }
        public List<Employee> AddedEmployees { get; } = [];
        public List<CancellationToken> AddedCancellationTokens { get; } = [];
        public int UpdateCallCount { get; private set; }
        public List<Employee> UpdatedExistingEmployees { get; } = [];
        public List<Employee> UpdatedEmployees { get; } = [];
        public int DeleteCallCount { get; private set; }
        public List<Employee> DeletedEmployees { get; } = [];
        public int SaveChangesCallCount { get; private set; }
        public CancellationToken SaveChangesCancellationToken { get; private set; }

        public Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken)
        {
            GetAllCallCount++;
            GetAllCancellationToken = cancellationToken;
            return GetAllException is null
                ? Task.FromResult<IReadOnlyList<Employee>>(Employees.ToArray())
                : Task.FromException<IReadOnlyList<Employee>>(GetAllException);
        }

        public Task<Employee?> GetByIdAsync(int id, bool trackChanges, CancellationToken cancellationToken)
        {
            GetByIdCalls.Add((id, trackChanges, cancellationToken));
            return Task.FromResult(Employees.SingleOrDefault(employee => employee.Id == id));
        }

        public Task<bool> EmployeeCodeExistsAsync(string employeeCode, int? excludedId, CancellationToken cancellationToken)
        {
            EmployeeCodeChecks.Add((employeeCode, excludedId, cancellationToken));
            return Task.FromResult(Employees.Any(employee =>
                employee.EmployeeCode == employeeCode && employee.Id != excludedId));
        }

        public Task<bool> EmailExistsAsync(string email, int? excludedId, CancellationToken cancellationToken)
        {
            EmailChecks.Add((email, excludedId, cancellationToken));
            return Task.FromResult(Employees.Any(employee =>
                employee.Email == email && employee.Id != excludedId));
        }

        public Task AddAsync(Employee employee, CancellationToken cancellationToken)
        {
            AddCallCount++;
            AddedEmployees.Add(employee);
            AddedCancellationTokens.Add(cancellationToken);
            Employees.Add(employee);
            return Task.CompletedTask;
        }

        public void Update(Employee existingEmployee, Employee updatedEmployee)
        {
            UpdateCallCount++;
            UpdatedExistingEmployees.Add(existingEmployee);
            UpdatedEmployees.Add(updatedEmployee);
            existingEmployee.EmployeeCode = updatedEmployee.EmployeeCode;
            existingEmployee.FirstName = updatedEmployee.FirstName;
            existingEmployee.LastName = updatedEmployee.LastName;
            existingEmployee.Email = updatedEmployee.Email;
            existingEmployee.PhoneNumber = updatedEmployee.PhoneNumber;
            existingEmployee.Department = updatedEmployee.Department;
            existingEmployee.Designation = updatedEmployee.Designation;
            existingEmployee.Salary = updatedEmployee.Salary;
            existingEmployee.DateOfJoining = updatedEmployee.DateOfJoining;
            existingEmployee.IsActive = updatedEmployee.IsActive;
        }

        public void Delete(Employee employee)
        {
            DeleteCallCount++;
            DeletedEmployees.Add(employee);
            Employees.Remove(employee);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCallCount++;
            SaveChangesCancellationToken = cancellationToken;
            return Task.CompletedTask;
        }
    }
}