using AZ204_Azure_EmployeeAPI.Data;
using AZ204_Azure_EmployeeAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace AZ204_Azure_EmployeeAPI.Repositories;

public sealed class EmployeeRepository(ApplicationDbContext dbContext) : IEmployeeRepository
{
    public async Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Employees
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public Task<Employee?> GetByIdAsync(
        int id,
        bool trackChanges,
        CancellationToken cancellationToken)
    {
        IQueryable<Employee> query = dbContext.Employees;

        if (!trackChanges)
        {
            query = query.AsNoTracking();
        }

        return query.FirstOrDefaultAsync(employee => employee.Id == id, cancellationToken);
    }

    public Task<bool> EmployeeCodeExistsAsync(
        string employeeCode,
        int? excludedId,
        CancellationToken cancellationToken)
    {
        return dbContext.Employees
            .AsNoTracking()
            .Where(employee => excludedId == null || employee.Id != excludedId.Value)
            .AnyAsync(employee => employee.EmployeeCode == employeeCode, cancellationToken);
    }

    public Task<bool> EmailExistsAsync(
        string email,
        int? excludedId,
        CancellationToken cancellationToken)
    {
        return dbContext.Employees
            .AsNoTracking()
            .Where(employee => excludedId == null || employee.Id != excludedId.Value)
            .AnyAsync(employee => employee.Email == email, cancellationToken);
    }

    public async Task AddAsync(Employee employee, CancellationToken cancellationToken)
    {
        await dbContext.Employees.AddAsync(employee, cancellationToken);
    }

    public void Update(Employee existingEmployee, Employee updatedEmployee)
    {
        dbContext.Entry(existingEmployee).CurrentValues.SetValues(updatedEmployee);
    }

    public void Delete(Employee employee)
    {
        dbContext.Employees.Remove(employee);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
