using System.ComponentModel.DataAnnotations;

namespace AZ204_Azure_EmployeeAPI.Models;

/// <summary>
/// Represents an employee.
/// </summary>
public class Employee
{
    /// <summary>Unique identifier. Assigned by the server.</summary>
    [Required]
    public int Id { get; set; }

    /// <summary>Business code of the employee, e.g. EMP001.</summary>
    [Required, StringLength(20, MinimumLength = 3)]
    public string EmployeeCode { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = string.Empty;

    [Required, Phone, StringLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Department { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Designation { get; set; } = string.Empty;

    [Range(0.01, 100000000)]
    public decimal Salary { get; set; }

    [Required]
    public DateTime DateOfJoining { get; set; }

    [Required]
    public bool IsActive { get; set; } = true;
}
