using AZ204_Azure_EmployeeAPI.Models;

namespace AZ204_Azure_EmployeeAPI.Services;

public interface IEmployeeService
{
    Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken);

    Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<EmployeeOperationResult> CreateAsync(Employee employee, CancellationToken cancellationToken);

    Task<EmployeeOperationResult> UpdateAsync(int id, Employee employee, CancellationToken cancellationToken);

    Task<EmployeeOperationResult> DeleteAsync(int id, CancellationToken cancellationToken);
}
