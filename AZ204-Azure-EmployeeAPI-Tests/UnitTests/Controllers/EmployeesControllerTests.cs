using AZ204_Azure_EmployeeAPI.Controllers;
using AZ204_Azure_EmployeeAPI.Models;
using AZ204_Azure_EmployeeAPI.Services;
using AZ204_Azure_EmployeeAPI_Tests.UnitTests.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace AZ204_Azure_EmployeeAPI_Tests.UnitTests.Controllers;

public sealed class EmployeesControllerTests
{
    [Fact]
    public async Task GetAll_ServiceReturnsEmployees_ReturnsOkWithSameCollection()
    {
        // Arrange
        var employees = new[] { CreateEmployee(3, "EMP003"), CreateEmployee(8, "EMP008") };
        var service = new EmployeeServiceFake { GetAllResult = employees };
        var controller = new EmployeesController(service, NullLogger<EmployeesController>.Instance);
        var cancellationToken = new CancellationToken(canceled: true);

        // Act
        var result = await controller.GetAll(cancellationToken);

        // Assert
        var response = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(200, response.StatusCode);
        Assert.Same(employees, response.Value);
        Assert.Equal(cancellationToken, Assert.Single(service.GetAllCalls));
        Assert.Empty(service.GetByIdCalls);
    }

    [Fact]
    public async Task GetAll_ServiceReturnsEmptyCollection_ReturnsOkWithEmptyBody()
    {
        // Arrange
        IReadOnlyList<Employee> employees = Array.Empty<Employee>();
        var service = new EmployeeServiceFake { GetAllResult = employees };
        var controller = new EmployeesController(service, NullLogger<EmployeesController>.Instance);

        // Act
        var result = await controller.GetAll(CancellationToken.None);

        // Assert
        var response = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(200, response.StatusCode);
        Assert.Same(employees, response.Value);
        Assert.Empty(Assert.IsType<IEnumerable<Employee>>(response.Value, exactMatch: false));
        Assert.Single(service.GetAllCalls);
    }

    [Fact]
    public async Task GetById_ExistingEmployee_ReturnsOkWithEmployee()
    {
        // Arrange
        const int id = 27;
        var employee = CreateEmployee(id, "EMP027");
        var service = new EmployeeServiceFake { GetByIdResult = employee };
        var controller = new EmployeesController(service, NullLogger<EmployeesController>.Instance);
        var cancellationToken = new CancellationToken(canceled: true);

        // Act
        var result = await controller.GetById(id, cancellationToken);

        // Assert
        var response = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(200, response.StatusCode);
        Assert.Same(employee, response.Value);
        Assert.Equal((id, cancellationToken), Assert.Single(service.GetByIdCalls));
        Assert.Empty(service.CreateCalls);
    }

    [Fact]
    public async Task GetById_MissingEmployee_ReturnsNotFound()
    {
        // Arrange
        const int id = 404;
        var service = new EmployeeServiceFake { GetByIdResult = null };
        var controller = new EmployeesController(service, NullLogger<EmployeesController>.Instance);
        var cancellationToken = CancellationToken.None;

        // Act
        var result = await controller.GetById(id, cancellationToken);

        // Assert
        var response = Assert.IsType<NotFoundResult>(result.Result);
        Assert.Equal(404, response.StatusCode);
        Assert.Equal((id, cancellationToken), Assert.Single(service.GetByIdCalls));
        Assert.Empty(service.CreateCalls);
    }

    [Fact]
    public async Task Create_ValidEmployee_ReturnsCreatedAtGetById()
    {
        // Arrange
        var employee = CreateEmployee(0, "EMP913");
        employee.Id = 913;
        var service = new EmployeeServiceFake { CreateResult = EmployeeOperationResult.Success(employee) };
        var controller = new EmployeesController(service, NullLogger<EmployeesController>.Instance);
        var cancellationToken = new CancellationToken(canceled: true);

        // Act
        var result = await controller.Create(employee, cancellationToken);

        // Assert
        var response = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(201, response.StatusCode);
        Assert.Equal(nameof(EmployeesController.GetById), response.ActionName);
        Assert.Equal(913, response.RouteValues!["id"]);
        Assert.Same(employee, response.Value);
        Assert.Equal((employee, cancellationToken), Assert.Single(service.CreateCalls));
        Assert.Empty(service.UpdateCalls);
    }

    [Fact]
    public async Task Create_InvalidModelStateAndServiceValidationFailure_ReturnsValidationProblem()
    {
        // Arrange
        var employee = CreateEmployee(0, "");
        IReadOnlyDictionary<string, string[]> serviceErrors = new Dictionary<string, string[]>
        {
            [nameof(Employee.EmployeeCode)] = ["EmployeeCode already exists."]
        };
        var service = new EmployeeServiceFake
        {
            CreateResult = EmployeeOperationResult.ValidationFailure(serviceErrors)
        };
        var controller = new EmployeesController(service, NullLogger<EmployeesController>.Instance);
        controller.ModelState.AddModelError(nameof(Employee.Email), "Email is required.");
        var cancellationToken = CancellationToken.None;

        // Act
        var result = await controller.Create(employee, cancellationToken);

        // Assert
        var response = Assert.IsType<ObjectResult>(result.Result);
        Assert.Null(response.StatusCode);
        var problem = Assert.IsType<ValidationProblemDetails>(response.Value);
        Assert.Null(problem.Status);
        Assert.Equal(["Email is required."], problem.Errors[nameof(Employee.Email)]);
        Assert.Equal(["EmployeeCode already exists."], problem.Errors[nameof(Employee.EmployeeCode)]);
        Assert.Equal((employee, cancellationToken), Assert.Single(service.CreateCalls));
        Assert.Empty(service.UpdateCalls);
    }

    [Fact]
    public async Task Update_ExistingEmployee_ReturnsOkWithUpdatedEmployee()
    {
        // Arrange
        const int id = 17;
        var employee = CreateEmployee(0, "EMP017");
        var service = new EmployeeServiceFake { UpdateResult = EmployeeOperationResult.Success(employee) };
        var controller = new EmployeesController(service, NullLogger<EmployeesController>.Instance);
        var cancellationToken = new CancellationToken(canceled: true);

        // Act
        var result = await controller.Update(id, employee, cancellationToken);

        // Assert
        var response = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(200, response.StatusCode);
        Assert.Same(employee, response.Value);
        Assert.Equal((id, employee, cancellationToken), Assert.Single(service.UpdateCalls));
        Assert.Empty(service.DeleteCalls);
    }

    [Fact]
    public async Task Update_MissingEmployee_ReturnsNotFound()
    {
        // Arrange
        const int id = 404;
        var employee = CreateEmployee(0, "EMP404");
        var service = new EmployeeServiceFake { UpdateResult = EmployeeOperationResult.NotFoundResult() };
        var controller = new EmployeesController(service, NullLogger<EmployeesController>.Instance);
        var cancellationToken = CancellationToken.None;

        // Act
        var result = await controller.Update(id, employee, cancellationToken);

        // Assert
        var response = Assert.IsType<NotFoundResult>(result.Result);
        Assert.Equal(404, response.StatusCode);
        Assert.Equal((id, employee, cancellationToken), Assert.Single(service.UpdateCalls));
        Assert.Empty(service.DeleteCalls);
    }

    [Fact]
    public async Task Update_BodyIdDoesNotMatchRoute_ReturnsValidationProblemWithoutCallingService()
    {
        // Arrange
        const int routeId = 12;
        var employee = CreateEmployee(13, "EMP013");
        var service = new EmployeeServiceFake();
        var logger = new RecordingLogger<EmployeesController>();
        var controller = new EmployeesController(service, logger);

        // Act
        var result = await controller.Update(routeId, employee, CancellationToken.None);

        // Assert
        var response = Assert.IsType<ObjectResult>(result.Result);
        Assert.Null(response.StatusCode);
        var problem = Assert.IsType<ValidationProblemDetails>(response.Value);
        Assert.Null(problem.Status);
        Assert.Equal(
            "Id in the body does not match the id in the route.",
            Assert.Single(problem.Errors[nameof(Employee.Id)]));
        Assert.Empty(service.UpdateCalls);
        Assert.Empty(service.GetByIdCalls);
        var warning = Assert.Single(logger.Entries);
        Assert.Equal(Microsoft.Extensions.Logging.LogLevel.Warning, warning.Level);
        Assert.Contains("RouteEmployeeId: 12, BodyEmployeeId: 13", warning.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Update_ServiceValidationFailure_ReturnsValidationProblem()
    {
        // Arrange
        const int id = 22;
        var employee = CreateEmployee(0, "EMP022");
        IReadOnlyDictionary<string, string[]> errors = new Dictionary<string, string[]>
        {
            [nameof(Employee.Email)] = ["Email already exists."]
        };
        var service = new EmployeeServiceFake
        {
            UpdateResult = EmployeeOperationResult.ValidationFailure(errors)
        };
        var controller = new EmployeesController(service, NullLogger<EmployeesController>.Instance);

        // Act
        var result = await controller.Update(id, employee, CancellationToken.None);

        // Assert
        var response = Assert.IsType<ObjectResult>(result.Result);
        Assert.Null(response.StatusCode);
        var problem = Assert.IsType<ValidationProblemDetails>(response.Value);
        Assert.Null(problem.Status);
        Assert.Equal(["Email already exists."], problem.Errors[nameof(Employee.Email)]);
        Assert.Equal((id, employee, CancellationToken.None), Assert.Single(service.UpdateCalls));
        Assert.Empty(service.DeleteCalls);
    }

    [Fact]
    public async Task Delete_ExistingEmployee_ReturnsOkWithRemovedEmployee()
    {
        // Arrange
        const int id = 31;
        var employee = CreateEmployee(id, "EMP031");
        var service = new EmployeeServiceFake { DeleteResult = EmployeeOperationResult.Success(employee) };
        var controller = new EmployeesController(service, NullLogger<EmployeesController>.Instance);
        var cancellationToken = new CancellationToken(canceled: true);

        // Act
        var result = await controller.Delete(id, cancellationToken);

        // Assert
        var response = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(200, response.StatusCode);
        Assert.Same(employee, response.Value);
        Assert.Equal((id, cancellationToken), Assert.Single(service.DeleteCalls));
        Assert.Empty(service.UpdateCalls);
    }

    [Fact]
    public async Task Delete_MissingEmployee_ReturnsNotFound()
    {
        // Arrange
        const int id = 404;
        var service = new EmployeeServiceFake { DeleteResult = EmployeeOperationResult.NotFoundResult() };
        var controller = new EmployeesController(service, NullLogger<EmployeesController>.Instance);
        var cancellationToken = CancellationToken.None;

        // Act
        var result = await controller.Delete(id, cancellationToken);

        // Assert
        var response = Assert.IsType<NotFoundResult>(result.Result);
        Assert.Equal(404, response.StatusCode);
        Assert.Equal((id, cancellationToken), Assert.Single(service.DeleteCalls));
        Assert.Empty(service.UpdateCalls);
    }

    private static void AssertValidationProblemContract(string actionName)
    {
        var action = typeof(EmployeesController).GetMethod(actionName);
        Assert.NotNull(action);
        var badRequest = Assert.Single(action!.GetCustomAttributes(typeof(ProducesResponseTypeAttribute), inherit: true)
            .Cast<ProducesResponseTypeAttribute>(),
            attribute => attribute.Type == typeof(ValidationProblemDetails));
        Assert.Equal(400, badRequest.StatusCode);
    }
    private static Employee CreateEmployee(int id, string employeeCode) => new()
    {
        Id = id,
        EmployeeCode = employeeCode,
        FirstName = "Riley",
        LastName = "Morgan",
        Email = "riley.morgan@example.test",
        PhoneNumber = "555-0101",
        Department = "Engineering",
        Designation = "Developer",
        Salary = 85000m,
        DateOfJoining = new DateTime(2024, 1, 15),
        IsActive = true
    };

    private sealed class EmployeeServiceFake : IEmployeeService
    {
        public IReadOnlyList<Employee> GetAllResult { get; set; } = Array.Empty<Employee>();
        public Employee? GetByIdResult { get; set; }
        public EmployeeOperationResult CreateResult { get; set; } = EmployeeOperationResult.ValidationFailure(
            new Dictionary<string, string[]> { ["Fake"] = ["No create result configured."] });
        public EmployeeOperationResult UpdateResult { get; set; } = EmployeeOperationResult.ValidationFailure(
            new Dictionary<string, string[]> { ["Fake"] = ["No update result configured."] });
        public EmployeeOperationResult DeleteResult { get; set; } = EmployeeOperationResult.NotFoundResult();

        public List<CancellationToken> GetAllCalls { get; } = [];
        public List<(int Id, CancellationToken CancellationToken)> GetByIdCalls { get; } = [];
        public List<(Employee Employee, CancellationToken CancellationToken)> CreateCalls { get; } = [];
        public List<(int Id, Employee Employee, CancellationToken CancellationToken)> UpdateCalls { get; } = [];
        public List<(int Id, CancellationToken CancellationToken)> DeleteCalls { get; } = [];

        public Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken)
        {
            GetAllCalls.Add(cancellationToken);
            return Task.FromResult(GetAllResult);
        }

        public Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            GetByIdCalls.Add((id, cancellationToken));
            return Task.FromResult(GetByIdResult);
        }

        public Task<EmployeeOperationResult> CreateAsync(Employee employee, CancellationToken cancellationToken)
        {
            CreateCalls.Add((employee, cancellationToken));
            return Task.FromResult(CreateResult);
        }

        public Task<EmployeeOperationResult> UpdateAsync(int id, Employee employee, CancellationToken cancellationToken)
        {
            UpdateCalls.Add((id, employee, cancellationToken));
            return Task.FromResult(UpdateResult);
        }

        public Task<EmployeeOperationResult> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            DeleteCalls.Add((id, cancellationToken));
            return Task.FromResult(DeleteResult);
        }
    }
}