# LensFlow by HPXpert

## Engineering Rules

LensFlow is an enterprise web platform for Lens Art.

## Stack

Frontend:
- Angular
- TypeScript
- SCSS

Backend:
- ASP.NET Core
- .NET 10 LTS
- REST API
- SignalR

Persistence:
- SQL Server
- Entity Framework Core

Testing:
- xUnit
- Integration tests
- E2E tests

## Architecture

Use a modular monolith.

Projects:

- LensFlow.Api
- LensFlow.Application
- LensFlow.Domain
- LensFlow.Infrastructure

Dependencies:

- Domain references no LensFlow projects.
- Application may reference Domain.
- Infrastructure may reference Application and Domain.
- Api may reference Application and Infrastructure.

Do not introduce microservices.

## Business Modules

- Configuration
- Sales
- Production
- Logistics
- Purchasing
- Finance
- Reporting

Business functionality must belong to a defined module.

## API

Use REST conventions under:

/api/v1

Do not use endpoints such as:

/getUsers
/saveProduct

Use appropriate HTTP methods and status codes.

## Authentication and Authorization

Backend authorization is mandatory.

Never rely only on frontend authorization.

Use permission-based RBAC.

Examples:

Users.View
Users.Manage
Roles.Manage
Branches.Manage
Warehouses.Manage
Sales.View
Sales.Create
Production.View
Production.Edit
Waste.Create
Waste.Approve
Inventory.View
Inventory.Adjust
Finance.View
Finance.RegisterPayment

## Database

Use Entity Framework Core.

All schema changes must use migrations.

Do not manually modify the production schema.

Use database transactions when one business operation changes
multiple records.

Do not physically delete critical business records unless explicitly
required.

## Audit

Critical operations must record:

- User
- Timestamp
- Action
- Entity
- Entity ID
- Previous values where applicable
- New values where applicable
- Correlation ID

## Inventory

Inventory quantities must never change without an inventory movement.

## Production

Work orders use controlled state transitions.

OD and OI may have independent:

- Prescription values
- Material
- Treatment
- Production state
- Incidents

Waste replacement requires authorization.

## SignalR

REST performs commands and business operations.

SignalR communicates real-time events.

SignalR must not replace REST APIs.

## Validation

Never trust frontend input.

All business rules must be validated by the backend.

## Security

Never commit secrets.

Never store plaintext passwords.

Production uses HTTPS.

Authorization must be enforced by the backend.

## Testing

Every important business rule requires tests.

Before completing a task:

dotnet build
dotnet test

must pass.

## Code Quality

Do not modify unrelated modules.

Prefer clear code over clever code.

Use asynchronous APIs for I/O.

Do not add dependencies without justification.

Avoid duplicated business logic.

## Definition of Done

A feature is complete only when:

1. Implementation is finished.
2. Backend validation exists.
3. Authorization exists where required.
4. Audit requirements are satisfied.
5. Tests are implemented.
6. Build passes.
7. Tests pass.
8. API contract is documented.
9. Relevant documentation is updated.
10. Acceptance criteria are satisfied.