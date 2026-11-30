# LensFlow by HPXpert

Enterprise management platform for Lens Art.

## Technology Stack

- Angular + TypeScript
- ASP.NET Core / .NET 10
- Entity Framework Core
- SQL Server
- SignalR
- xUnit

## Business Modules

1. Configuration
2. Sales
3. Production
4. Logistics
5. Purchasing
6. Finance
7. Dashboard

## Backend

Solution:

apps/api/LensFlow.slnx

Projects:

- LensFlow.Api
- LensFlow.Application
- LensFlow.Domain
- LensFlow.Infrastructure

## Tests

- LensFlow.UnitTests
- LensFlow.IntegrationTests

## Build

dotnet build apps/api/LensFlow.slnx

## Test

dotnet test apps/api/LensFlow.slnx

## Environments

- DEV
- QA
- PROD