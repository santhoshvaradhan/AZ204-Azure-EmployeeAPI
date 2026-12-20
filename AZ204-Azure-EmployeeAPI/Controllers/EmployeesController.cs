using AZ204_Azure_EmployeeAPI.Models;
using AZ204_Azure_EmployeeAPI.Services;
using Microsoft.AspNetCore.Mvc;

namespace AZ204_Azure_EmployeeAPI.Controllers;

/// <summary>
/// Manages employees.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class EmployeesController(
    IEmployeeService employeeService,
    ILogger<EmployeesController> logger) : ControllerBase
{
    /// <summary>
    /// Gets all employees.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of employees.</returns>
    /// <response code="200">Returns the list of employees.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<Employee>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<Employee>>> GetAll(CancellationToken ct)
    {
        return Ok(await employeeService.GetAllAsync(ct));
    }

    /// <summary>
    /// Gets an employee by id.
    /// </summary>
    /// <param name="id">Employee id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">Returns the employee.</response>
    /// <response code="404">Employee not found.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(Employee), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Employee>> GetById(int id, CancellationToken ct)
    {
        var employee = await employeeService.GetByIdAsync(id, ct);
        return employee is null ? NotFound() : Ok(employee);
    }

    /// <summary>
    /// Creates a new employee.
    /// </summary>
    /// <param name="employee">Employee details. Id is ignored and assigned by the server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="201">Employee created.</response>
    /// <response code="400">Invalid request or duplicate employee code/email.</response>
    [HttpPost]
    [ProducesResponseType(typeof(Employee), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Employee>> Create([FromBody] Employee employee, CancellationToken ct)
    {
        var result = await employeeService.CreateAsync(employee, ct);
        if (!result.Succeeded)
        {
            AddValidationErrors(result.Errors);
            return ValidationProblem(ModelState);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Employee!.Id }, result.Employee);
    }

    /// <summary>
    /// Updates an existing employee.
    /// </summary>
    /// <param name="id">Employee id.</param>
    /// <param name="employee">Updated employee details.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">Employee updated.</response>
    /// <response code="400">Invalid request, id mismatch, or duplicate employee code/email.</response>
    /// <response code="404">Employee not found.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(Employee), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Employee>> Update(int id, [FromBody] Employee employee, CancellationToken ct)
    {
        if (employee.Id != 0 && employee.Id != id)
        {
            logger.LogWarning(
                "Employee update was rejected because the route and body ids do not match. RouteEmployeeId: {RouteEmployeeId}, BodyEmployeeId: {BodyEmployeeId}",
                id,
                employee.Id);
            ModelState.AddModelError(nameof(Employee.Id), "Id in the body does not match the id in the route.");
            return ValidationProblem(ModelState);
        }

        var result = await employeeService.UpdateAsync(id, employee, ct);
        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            AddValidationErrors(result.Errors);
            return ValidationProblem(ModelState);
        }

        return Ok(result.Employee);
    }

    /// <summary>
    /// Deletes an employee.
    /// </summary>
    /// <param name="id">Employee id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">Employee deleted; returns the removed employee.</response>
    /// <response code="404">Employee not found.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(typeof(Employee), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Employee>> Delete(int id, CancellationToken ct)
    {
        var result = await employeeService.DeleteAsync(id, ct);
        return result.NotFound ? NotFound() : Ok(result.Employee);
    }

    private void AddValidationErrors(IReadOnlyDictionary<string, string[]> errors)
    {
        foreach (var error in errors)
        {
            foreach (var message in error.Value)
            {
                ModelState.AddModelError(error.Key, message);
            }
        }
    }
}

