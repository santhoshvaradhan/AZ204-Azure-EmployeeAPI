using AZ204_Azure_EmployeeAPI.Models;

namespace AZ204_Azure_EmployeeAPI.Services;

public sealed class EmployeeOperationResult
{
    private EmployeeOperationResult(
        Employee? employee,
        bool notFound,
        IReadOnlyDictionary<string, string[]> errors)
    {
        Employee = employee;
        NotFound = notFound;
        Errors = errors;
    }

    public Employee? Employee { get; }

    public bool NotFound { get; }

    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public bool Succeeded => !NotFound && Errors.Count == 0;

    public static EmployeeOperationResult Success(Employee employee) =>
        new(employee, false, new Dictionary<string, string[]>());

    public static EmployeeOperationResult NotFoundResult() =>
        new(null, true, new Dictionary<string, string[]>());

    public static EmployeeOperationResult ValidationFailure(
        IReadOnlyDictionary<string, string[]> errors) =>
        new(null, false, errors);
}
