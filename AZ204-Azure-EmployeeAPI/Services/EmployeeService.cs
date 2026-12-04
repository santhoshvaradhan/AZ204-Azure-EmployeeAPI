using AZ204_Azure_EmployeeAPI.Models;
using AZ204_Azure_EmployeeAPI.Repositories;

namespace AZ204_Azure_EmployeeAPI.Services;

public sealed class EmployeeService(IEmployeeRepository employeeRepository) : IEmployeeService
{
    public Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken)
    {
        return employeeRepository.GetAllAsync(cancellationToken);
    }

    public Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return employeeRepository.GetByIdAsync(id, trackChanges: false, cancellationToken);
    }

    public async Task<EmployeeOperationResult> CreateAsync(
        Employee employee,
        CancellationToken cancellationToken)
    {
        var errors = await ValidateUniquenessAsync(employee, excludedId: null, cancellationToken);
        if (errors.Count > 0)
        {
            return EmployeeOperationResult.ValidationFailure(errors);
        }

        employee.Id = 0;
        await employeeRepository.AddAsync(employee, cancellationToken);
        await employeeRepository.SaveChangesAsync(cancellationToken);

        return EmployeeOperationResult.Success(employee);
    }

    public async Task<EmployeeOperationResult> UpdateAsync(
        int id,
        Employee employee,
        CancellationToken cancellationToken)
    {
        var existingEmployee = await employeeRepository.GetByIdAsync(
            id,
            trackChanges: true,
            cancellationToken);

        if (existingEmployee is null)
        {
            return EmployeeOperationResult.NotFoundResult();
        }

        var errors = await ValidateUniquenessAsync(employee, id, cancellationToken);
        if (errors.Count > 0)
        {
            return EmployeeOperationResult.ValidationFailure(errors);
        }

        employee.Id = id;
        employeeRepository.Update(existingEmployee, employee);
        await employeeRepository.SaveChangesAsync(cancellationToken);

        return EmployeeOperationResult.Success(existingEmployee);
    }

    public async Task<EmployeeOperationResult> DeleteAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var employee = await employeeRepository.GetByIdAsync(
            id,
            trackChanges: true,
            cancellationToken);

        if (employee is null)
        {
            return EmployeeOperationResult.NotFoundResult();
        }

        employeeRepository.Delete(employee);
        await employeeRepository.SaveChangesAsync(cancellationToken);

        return EmployeeOperationResult.Success(employee);
    }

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
}
