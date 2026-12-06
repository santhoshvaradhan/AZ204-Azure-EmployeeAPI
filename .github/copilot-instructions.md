# Copilot Instructions

## Project
- This repository contains a .NET 10 ASP.NET Core Web API for employee management.
- The API project is `AZ204-Azure-EmployeeAPI`; its namespace is `AZ204_Azure_EmployeeAPI`.
- The API uses Azure Blob Storage and Entity Framework Core with SQL Server.
- Nullable reference types and implicit usings are enabled.

## Implementation guidance
- Follow the existing project structure, naming, formatting, and dependency-injection patterns.
- Prefer focused, minimal changes that preserve existing API behavior unless a behavior change is requested.
- Keep controller actions thin; put service and persistence behavior in the appropriate existing layers.
- Use asynchronous APIs and propagate `CancellationToken` where the surrounding API already supports it.
- Validate external input and return the established API response/status patterns.
- Do not hard-code credentials or other secrets. Use the existing configuration and secret-management approach.
- Update relevant tests and documentation when behavior or public API contracts change.
- Build the affected project and run relevant tests after code changes.
