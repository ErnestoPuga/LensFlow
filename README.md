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

## Frontend

Application:

`apps/web`

```powershell
cd apps/web
npm install
npm start
```

The development frontend runs at `https://localhost:4200` and calls the API at
`https://localhost:7178/api/v1` using the Identity authentication cookie.

Both origins use HTTPS so the development flow remains compatible with the
secure, `SameSite=Strict` Identity cookie. The browser may require trusting the
local development certificates the first time.

The responses from `POST /api/v1/auth/login` and `GET /api/v1/auth/me`
include the authenticated user's roles and effective `permissions`. The
frontend uses those permissions to tailor navigation; authorization remains
enforced by the API.

## Tests

- LensFlow.UnitTests
- LensFlow.IntegrationTests

## Build

dotnet build apps/api/LensFlow.slnx

```powershell
cd apps/web
npm run build
```

## Test

dotnet test apps/api/LensFlow.slnx

## Environments

- DEV
- QA
- PROD
