using System.ComponentModel.DataAnnotations;
using AZ204_Azure_EmployeeAPI.Models;

namespace AZ204_Azure_EmployeeAPI_Tests.UnitTests.Models;

public sealed class EmployeeTests
{
    [Fact]
    public void Validate_EmployeeWithRepresentativeValidFields_PassesAllAnnotations()
    {
        // Arrange
        var employee = CreateValidEmployee();

        // Act
        var errors = Validate(employee);

        // Assert
        Assert.Empty(errors);
        Assert.Equal("EMP042", employee.EmployeeCode);
        Assert.Equal(87500m, employee.Salary);
    }

    [Fact]
    public void Validate_EmptyEmployeeCode_ReturnsRequiredError()
    {
        // Arrange
        var employee = CreateValidEmployee();
        employee.EmployeeCode = string.Empty;

        // Act
        var errors = Validate(employee);

        // Assert
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(Employee.EmployeeCode)));
        Assert.DoesNotContain(errors, error => error.MemberNames.Contains(nameof(Employee.Email)));
    }

    [Fact]
    public void Validate_EmptyFirstName_ReturnsRequiredError()
    {
        // Arrange
        var employee = CreateValidEmployee();
        employee.FirstName = string.Empty;

        // Act
        var errors = Validate(employee);

        // Assert
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(Employee.FirstName)));
        Assert.Equal("EMP042", employee.EmployeeCode);
    }

    [Fact]
    public void Validate_EmployeeCodeBelowMinimumLength_ReturnsLengthError()
    {
        // Arrange
        var employee = CreateValidEmployee();
        employee.EmployeeCode = "AB";

        // Act
        var errors = Validate(employee);

        // Assert
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(Employee.EmployeeCode)));
        Assert.Equal("AB", employee.EmployeeCode);
    }

    [Fact]
    public void Validate_EmployeeCodeAboveMaximumLength_ReturnsLengthError()
    {
        // Arrange
        var employee = CreateValidEmployee();
        employee.EmployeeCode = new string('E', 21);

        // Act
        var errors = Validate(employee);

        // Assert
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(Employee.EmployeeCode)));
        Assert.Equal(21, employee.EmployeeCode.Length);
    }

    [Fact]
    public void Validate_MalformedEmail_ReturnsEmailValidationError()
    {
        // Arrange
        var employee = CreateValidEmployee();
        employee.Email = "not-an-email";

        // Act
        var errors = Validate(employee);

        // Assert
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(Employee.Email)));
        Assert.DoesNotContain(errors, error => error.MemberNames.Contains(nameof(Employee.EmployeeCode)));
    }

    [Fact]
    public void Validate_SalaryAtMinimumBoundary_PassesRangeValidation()
    {
        // Arrange
        var employee = CreateValidEmployee();
        employee.Salary = 0.01m;

        // Act
        var errors = Validate(employee);

        // Assert
        Assert.DoesNotContain(errors, error => error.MemberNames.Contains(nameof(Employee.Salary)));
        Assert.Equal(0.01m, employee.Salary);
    }

    [Fact]
    public void Validate_SalaryAtMaximumBoundary_PassesRangeValidation()
    {
        // Arrange
        var employee = CreateValidEmployee();
        employee.Salary = 100000000m;

        // Act
        var errors = Validate(employee);

        // Assert
        Assert.DoesNotContain(errors, error => error.MemberNames.Contains(nameof(Employee.Salary)));
        Assert.Equal(100000000m, employee.Salary);
    }

    [Fact]
    public void Validate_SalaryBelowMinimumBoundary_ReturnsRangeError()
    {
        // Arrange
        var employee = CreateValidEmployee();
        employee.Salary = 0m;

        // Act
        var errors = Validate(employee);

        // Assert
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(Employee.Salary)));
        Assert.Equal(0m, employee.Salary);
    }

    [Fact]
    public void Validate_SalaryAboveMaximumBoundary_ReturnsRangeError()
    {
        // Arrange
        var employee = CreateValidEmployee();
        employee.Salary = 100000000.01m;

        // Act
        var errors = Validate(employee);

        // Assert
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(Employee.Salary)));
        Assert.Equal(100000000.01m, employee.Salary);
    }

    private static IList<ValidationResult> Validate(Employee employee)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(employee, new ValidationContext(employee), errors, validateAllProperties: true);
        return errors;
    }

    private static Employee CreateValidEmployee() => new()
    {
        Id = 42,
        EmployeeCode = "EMP042",
        FirstName = "Alexandra",
        LastName = "Morgan",
        Email = "alexandra.morgan@example.test",
        PhoneNumber = "+1 206 555 0142",
        Department = "Engineering",
        Designation = "Senior Developer",
        Salary = 87500m,
        DateOfJoining = new DateTime(2023, 5, 17),
        IsActive = true
    };
}
