using AZ204_Azure_EmployeeAPI.Data;
using AZ204_Azure_EmployeeAPI.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AZ204_Azure_EmployeeAPI.Repositories;

public sealed class EmployeeRepository(
    ApplicationDbContext dbContext,
    ILogger<EmployeeRepository> logger) : IEmployeeRepository
{
    public async Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken)
    {
        logger.LogDebug("Querying all employees.");
        return await dbContext.Employees
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public Task<Employee?> GetByIdAsync(
        int id,
        bool trackChanges,
        CancellationToken cancellationToken)
    {
        logger.LogDebug("Querying employee by id. EmployeeId: {EmployeeId}", id);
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
        logger.LogDebug("Checking employee code uniqueness.");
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
        logger.LogDebug("Checking employee email uniqueness.");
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
        logger.LogDebug("Saving employee database changes.");
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
