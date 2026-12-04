using AZ204_Azure_EmployeeAPI.Models;

namespace AZ204_Azure_EmployeeAPI.Repositories;

public interface IEmployeeRepository
{
    Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken);

    Task<Employee?> GetByIdAsync(int id, bool trackChanges, CancellationToken cancellationToken);

    Task<bool> EmployeeCodeExistsAsync(string employeeCode, int? excludedId, CancellationToken cancellationToken);

    Task<bool> EmailExistsAsync(string email, int? excludedId, CancellationToken cancellationToken);

    Task AddAsync(Employee employee, CancellationToken cancellationToken);

    void Update(Employee existingEmployee, Employee updatedEmployee);

    void Delete(Employee employee);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
