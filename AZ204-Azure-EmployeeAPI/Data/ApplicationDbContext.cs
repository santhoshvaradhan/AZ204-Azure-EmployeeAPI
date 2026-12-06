using AZ204_Azure_EmployeeAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace AZ204_Azure_EmployeeAPI.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Employee> Employees => Set<Employee>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.Property(e => e.Salary).HasPrecision(18, 2);

            entity.HasData(
                new Employee { Id = 1, EmployeeCode = "EMP001", FirstName = "John", LastName = "Doe", Email = "john.doe@contoso.com", PhoneNumber = "9876543210", Department = "IT", Designation = "Developer", Salary = 75000m, DateOfJoining = new DateTime(2022, 1, 10, 0, 0, 0, DateTimeKind.Utc), IsActive = true },
                new Employee { Id = 2, EmployeeCode = "EMP002", FirstName = "Jane", LastName = "Smith", Email = "jane.smith@contoso.com", PhoneNumber = "9123456780", Department = "HR", Designation = "HR Manager", Salary = 82000m, DateOfJoining = new DateTime(2021, 6, 1, 0, 0, 0, DateTimeKind.Utc), IsActive = true });
        });
    }
}
