using AZ204_Azure_EmployeeAPI.Models;
using AZ204_Azure_EmployeeAPI.Services;

namespace AZ204_Azure_EmployeeAPI_Tests.UnitTests.Services;

public sealed class EmployeeOperationResultTests
{
    [Fact]
    public void Success_ValidEmployee_ReturnsSucceededResult()
    {
        // Arrange
        var employee = new Employee { Id = 17, EmployeeCode = "EMP017" };

        // Act
        var result = EmployeeOperationResult.Success(employee);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Same(employee, result.Employee);
        Assert.False(result.NotFound);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void NotFoundResult_MissingEmployee_ReturnsNotFoundResult()
    {
        // Arrange
        var expectedEmptyErrors = 0;

        // Act
        var result = EmployeeOperationResult.NotFoundResult();

        // Assert
        Assert.False(result.Succeeded);
        Assert.True(result.NotFound);
        Assert.Null(result.Employee);
        Assert.Equal(expectedEmptyErrors, result.Errors.Count);
    }

    [Fact]
    public void ValidationFailure_InvalidInput_PreservesErrorsAndFails()
    {
        // Arrange
        IReadOnlyDictionary<string, string[]> errors = new Dictionary<string, string[]>
        {
            [nameof(Employee.Email)] = ["Email address is invalid."],
            [nameof(Employee.Salary)] = ["Salary is outside the permitted range."]
        };

        // Act
        var result = EmployeeOperationResult.ValidationFailure(errors);

        // Assert
        Assert.False(result.Succeeded);
        Assert.False(result.NotFound);
        Assert.Null(result.Employee);
        Assert.Same(errors, result.Errors);
        Assert.Equal("Email address is invalid.", Assert.Single(result.Errors[nameof(Employee.Email)]));
        Assert.Equal("Salary is outside the permitted range.", Assert.Single(result.Errors[nameof(Employee.Salary)]));
    }

    [Fact]
    public void Factory_InvalidArguments_UsesExistingSemanticsWithoutMutation()
    {
        // Arrange
        IReadOnlyDictionary<string, string[]> emptyErrors = new Dictionary<string, string[]>();

        // Act
        var result = EmployeeOperationResult.ValidationFailure(emptyErrors);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Null(result.Employee);
        Assert.False(result.NotFound);
        Assert.Same(emptyErrors, result.Errors);
        Assert.Empty(emptyErrors);
    }
}
