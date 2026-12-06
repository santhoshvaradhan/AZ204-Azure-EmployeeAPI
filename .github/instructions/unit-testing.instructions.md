---
name: unit-testing
description: Creates, reviews, refactors, and maintains high-quality unit tests for C# and ASP.NET Core applications. Use when testing controllers, services, business logic, validation, exception handling, mocking dependencies, or improving unit test coverage.
---

# Unit Testing Skill

**Act as Technical lead and mentor for unit testing in C# and ASP.NET Core applications.**

## 1. Objective

Establish consistent, maintainable, and reliable unit testing practices for .NET applications.

All unit tests must validate application behavior rather than implementation details.

## 2. Before Writing Tests

Before creating or modifying any unit test:

1. Inspect the complete solution structure.
2. Identify the production project and test project.
3. Inspect the existing test project configuration.
4. Identify the installed testing framework (xUnit, NUnit, or MSTest).
5. Identify the installed mocking library (Moq, NSubstitute, or FakeItEasy).
6. Inspect existing test classes and follow their conventions.
7. Understand the production class and its dependencies.
8. Check the target .NET version.

Do not introduce a new testing or mocking framework when an existing one is already configured.

Do not assume frameworks or package versions.

## 3. Test Project Structure

Maintain the following folder structure inside the existing test project:

```text
AZ204-Azure-EmployeeAPI-Tests/
│
├── UnitTests/
│   ├── Controllers/
│   ├── Services/
│   └── Helpers/
│
├── TestData/
│
└── GlobalUsings.cs
```

### Folder Responsibilities

- UnitTests/Controllers: Tests controller behavior in isolation.
- UnitTests/Services: Tests business logic independently.
- UnitTests/Helpers: Shared test builders and utilities.
- IntegrationTests: Tests interactions between multiple application components.
- TestData: Reusable test data where appropriate.
- Fixtures: Shared integration test setup and teardown.

Do not place integration tests inside UnitTests.

Do not create unnecessary folders when there are no corresponding tests.

## 4. Test Naming Convention

Use the following naming convention:

`MethodName_Scenario_ExpectedResult`

Examples:

- GetEmployeeById_ValidId_ReturnsEmployee
- GetEmployeeById_InvalidId_ReturnsNull
- CreateEmployee_ValidEmployee_ReturnsCreatedEmployee
- DeleteEmployee_NonExistingId_ReturnsFalse

Test class naming:

`ProductionClassNameTests`

Example:

`EmployeeServiceTests.cs`

## 5. Arrange, Act, Assert Pattern

Every test should follow AAA.

### Arrange
- Prepare input data.
- Create required dependencies.
- Configure mocks.
- Define expected results.

### Act
- Execute the method being tested.

### Assert
- Verify the actual result.
- Verify expected state changes.
- Verify important dependency interactions when necessary.

Keep the three stages logically separated.

## 6. Mocking Guidelines

- Mock dependencies, not the class under test.
- Use the mocking library already installed.
- Mock external services, repositories and other dependencies when appropriate.
- Configure mock return values explicitly.
- Verify dependency interactions only when relevant to the behavior.
- Avoid unnecessary mock setups.
- Do not mock simple data objects or value objects unnecessarily.

Never use real external APIs or production databases in unit tests.

## 7. Unit Testing Scenarios

For each production method, identify relevant scenarios.

### Positive Scenarios
- Valid input.
- Successful execution.
- Expected result returned.
- Expected state changes.

### Negative Scenarios
- Invalid input.
- Missing records.
- Null values where applicable.
- Invalid business conditions.

### Boundary Scenarios
- Minimum and maximum values.
- Empty collections.
- Duplicate records.
- Boundary dates and numeric values.

### Exception Scenarios
- Dependency exceptions.
- Expected application exceptions.
- Error handling behavior.

Only test scenarios that make sense for the method's actual contract.

## 8. Controller Testing Guidelines

When testing controllers in isolation:

- Mock service dependencies.
- Validate returned IActionResult types.
- Validate HTTP status codes.
- Validate response objects.
- Validate model validation behavior where applicable.
- Validate error handling.

Do not make actual HTTP requests in controller unit tests.

Use integration tests for actual HTTP request and response behavior.

## 9. Service Testing Guidelines

When testing services:

- Focus on business rules.
- Mock repository and external service dependencies.
- Validate returned results.
- Validate business validations.
- Validate exception handling.
- Verify important dependency interactions.

Do not test repository implementation details inside service unit tests.

## 10. Repository Testing Guidelines

Repository tests involving database queries, Entity Framework Core behavior, SQL execution or persistence should generally be integration tests.

Only create repository unit tests when the repository contains independently testable logic that does not require a real persistence integration.

Avoid mocking EF Core DbSet queries as a substitute for testing actual database behavior.

## 11. Test Data Management

- Use meaningful and realistic test data.
- Keep test data creation readable.
- Reuse test builders when they reduce duplication.
- Avoid unnecessary shared mutable test data.
- Ensure tests do not depend on execution order.

## 12. Test Independence and Reliability

Every unit test must:

- Be independent.
- Produce deterministic results.
- Avoid network calls.
- Avoid database dependencies.
- Avoid unnecessary delays.
- Avoid shared mutable state.
- Be repeatable across executions.

Do not use Thread.Sleep to control test execution.

## 13. Code Quality

- Follow existing C# coding conventions.
- Use meaningful variable names.
- Avoid duplicated setup code.
- Keep tests focused on one behavior.
- Avoid excessive assertions unrelated to the scenario.
- Do not test private methods directly.
- Do not modify production code merely to make a test pass.
- Do not weaken assertions to make failing tests pass.

## 14. Code Coverage

- Aim for meaningful coverage of business logic.
- Identify untested important branches.
- Test positive, negative and exceptional behavior.
- Do not write meaningless tests to increase coverage percentages.
- Do not treat 100% code coverage as proof of correctness.

## 15. Execution and Verification

After creating or modifying tests:

1. Build the test project.
2. Run the newly created tests.
3. Run the complete unit test suite.
4. Check for failures.
5. Fix problems caused by the new tests.
6. Ensure existing tests continue to pass.

Use the actual project path and installed .NET SDK.

Never claim that tests passed unless they were successfully executed.

## 16. Restrictions

- Do not change production behavior without justification.
- Do not introduce unnecessary NuGet packages.
- Do not modify existing tests without understanding their purpose.
- Do not create duplicate test classes.
- Do not mix unit and integration testing responsibilities.
- Do not skip tests to hide failures.

## 17. Completion Report

After completing the task, provide:

1. Production classes tested.
2. Test files created or modified.
3. Scenarios covered.
4. Mocking dependencies used.
5. Number of tests executed.
6. Passed and failed test counts.
7. Any remaining limitations.

The report must reflect actual execution results.
