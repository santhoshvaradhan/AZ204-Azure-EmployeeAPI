using AZ204_Azure_EmployeeAPI.Models;
using AZ204_Azure_EmployeeAPI.Repositories;
using Microsoft.Extensions.Logging;

namespace AZ204_Azure_EmployeeAPI.Services;

public sealed class EmployeeService(
    IEmployeeRepository employeeRepository,
    ILogger<EmployeeService> logger) : IEmployeeService
{
    public Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken) =>
        ExecuteWithErrorLoggingAsync("retrieve all employees", async () =>
        {
            var employees = await employeeRepository.GetAllAsync(cancellationToken);
            logger.LogInformation("Retrieved employees. EmployeeCount: {EmployeeCount}", employees.Count);
            return employees;
        });

    public Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        ExecuteWithErrorLoggingAsync("retrieve employee", async () =>
        {
            var employee = await employeeRepository.GetByIdAsync(id, trackChanges: false, cancellationToken);
            if (employee is null)
            {
                logger.LogWarning("Employee was not found. EmployeeId: {EmployeeId}", id);
                return null;
            }

            logger.LogInformation("Retrieved employee. EmployeeId: {EmployeeId}", id);
            return employee;
        });

    public Task<EmployeeOperationResult> CreateAsync(
        Employee employee,
        CancellationToken cancellationToken) =>
        ExecuteWithErrorLoggingAsync("create employee", async () =>
        {
            var errors = await ValidateUniquenessAsync(employee, excludedId: null, cancellationToken);
            if (errors.Count > 0)
            {
                logger.LogWarning("Employee creation was rejected by uniqueness validation.");
                return EmployeeOperationResult.ValidationFailure(errors);
            }

            employee.Id = 0;
            await employeeRepository.AddAsync(employee, cancellationToken);
            await employeeRepository.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Employee created successfully. EmployeeId: {EmployeeId}", employee.Id);
            return EmployeeOperationResult.Success(employee);
        });

    public Task<EmployeeOperationResult> UpdateAsync(
        int id,
        Employee employee,
        CancellationToken cancellationToken) =>
        ExecuteWithErrorLoggingAsync("update employee", async () =>
        {
            var existingEmployee = await employeeRepository.GetByIdAsync(
                id,
                trackChanges: true,
                cancellationToken);

            if (existingEmployee is null)
            {
                logger.LogWarning("Employee update was requested for a missing employee. EmployeeId: {EmployeeId}", id);
                return EmployeeOperationResult.NotFoundResult();
            }

            var errors = await ValidateUniquenessAsync(employee, id, cancellationToken);
            if (errors.Count > 0)
            {
                logger.LogWarning("Employee update was rejected by uniqueness validation. EmployeeId: {EmployeeId}", id);
                return EmployeeOperationResult.ValidationFailure(errors);
            }

            employee.Id = id;
            employeeRepository.Update(existingEmployee, employee);
            await employeeRepository.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Employee updated successfully. EmployeeId: {EmployeeId}", id);
            return EmployeeOperationResult.Success(existingEmployee);
        });

    public Task<EmployeeOperationResult> DeleteAsync(
        int id,
        CancellationToken cancellationToken) =>
        ExecuteWithErrorLoggingAsync("delete employee", async () =>
        {
            var employee = await employeeRepository.GetByIdAsync(
                id,
                trackChanges: true,
                cancellationToken);

            if (employee is null)
            {
                logger.LogWarning("Employee deletion was requested for a missing employee. EmployeeId: {EmployeeId}", id);
                return EmployeeOperationResult.NotFoundResult();
            }

            employeeRepository.Delete(employee);
            await employeeRepository.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Employee deleted successfully. EmployeeId: {EmployeeId}", id);
            return EmployeeOperationResult.Success(employee);
        });

    private async Task<IReadOnlyDictionary<string, string[]>> ValidateUniquenessAsync(
        Employee employee,
        int? excludedId,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (await employeeRepository.EmployeeCodeExistsAsync(
                employee.EmployeeCode,
                excludedId,
                cancellationToken))
        {
            errors[nameof(Employee.EmployeeCode)] = ["EmployeeCode already exists."];
        }

        if (await employeeRepository.EmailExistsAsync(
                employee.Email,
                excludedId,
                cancellationToken))
        {
            errors[nameof(Employee.Email)] = ["Email already exists."];
        }

        return errors;
    }

    private async Task<T> ExecuteWithErrorLoggingAsync<T>(string operation, Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Employee operation failed. Operation: {Operation}", operation);
            throw;
        }
    }
}
