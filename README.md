# MyBuddy Platform

MyBuddy is an employee management and workforce productivity platform. This repository contains the .NET 10 / Angular 22 foundation, local authentication, tenant membership and authorization, employee management, organization settings and manager-maintained daily attendance. Leave, hourly work check-ins, timesheets, dashboards, notifications, audit logging, Entra ID and external integrations are not implemented. Review the security and operational limitations below before any deployment.

## Structure

```text
src/
  MyBuddy.Domain/          Domain layer (no dependencies)
  MyBuddy.Application/     Application layer
  MyBuddy.Infrastructure/  EF Core, SQL Server, Identity and file storage
  MyBuddy.Api/             ASP.NET Core host, liveness check and API endpoints
frontend/mybuddy-web/      Angular application
tests/
  MyBuddy.UnitTests/       Domain unit tests
  MyBuddy.IntegrationTests/ API and database model tests
docs/Architecture/         Architecture and planned boundaries
docs/Development/          Phase progress
```

## Prerequisites

- .NET SDK 10.0.404 (or a later 10.0.4xx patch, as configured in `global.json`).
- Node.js `^22.22.3`, `^24.15.0`, or `>=26.0.0` and npm; the checked-in lockfile was generated with npm 10.9.9.
- SQL Server 2019 or later for authentication, employee data and migrations. `/health` remains a process-liveness endpoint and does not require the database.

## Run locally

From the repository root:

```sh
dotnet restore MyBuddy.sln
dotnet run --project src/MyBuddy.Api --launch-profile http
```

The API listens at `http://localhost:5210`; `GET /health` is a liveness check only and does not check the database. Configure SQL Server and the JWT signing key before using authentication or employee endpoints. The HTTPS launch profile is also available on port 7180; trust the ASP.NET Core development certificate if using it.

In another terminal:

```sh
cd frontend/mybuddy-web
npm ci
npm start
```

Open `http://localhost:4200`. The Angular development server proxies `/api` to `http://localhost:5210`; edit `frontend/mybuddy-web/proxy.conf.json` if the API uses another local URL. Production deployments should route the frontend and API through the same origin (or explicitly configure secure cross-origin cookies and CORS). Never put secrets in frontend environments.

## Database configuration

Provide the SQL Server connection string through a secret store or environment variable, not a checked-in file. For example, set `ConnectionStrings__MyBuddy` in the API process environment to a connection string appropriate for your SQL Server and authentication method. .NET user secrets (`dotnet user-secrets`) are another option for local development after initializing them for the API project. Follow your SQL Server deployment's TLS and credential requirements.

Configure secrets using environment variables or a secret store; do not commit them. For local development, set `ConnectionStrings__MyBuddy` and a randomly generated JWT signing key of at least 32 UTF-8 bytes:

```sh
export ConnectionStrings__MyBuddy='Server=localhost;Database=MyBuddy;User Id=...;Password=...;Encrypt=True;TrustServerCertificate=False'
export Authentication__Jwt__SigningKey="$(openssl rand -base64 48)"
```

The issuer and audience default to `MyBuddy.Api` and `MyBuddy.Client`; override with `Authentication__Jwt__Issuer` and `Authentication__Jwt__Audience` when needed. Access tokens last 15 minutes by default (maximum one hour); refresh tokens last 30 days by default (maximum 90 days). Refresh tokens are stored hashed in SQL Server and sent to the browser only in an HttpOnly, SameSite=Strict cookie. User passwords are hashed by ASP.NET Core Identity. SQL Server is required for registration, login, refresh, logout and employee APIs.

The migrations create the `Organization`, `Identity`, and `Employee` schemas. Apply them from the repository root with SQL Server available:

```sh
dotnet tool restore
dotnet ef database update --project src/MyBuddy.Infrastructure --startup-project src/MyBuddy.Api
```

The application does not automatically apply migrations or seed data. Use a suitably privileged deployment identity for migrations and a least-privileged identity for the running application. Employee documents are stored outside the web root under `src/MyBuddy.Api/App_Data/employee-documents` by default; set `EmployeeDocuments__StoragePath` to a persistent, access-controlled directory in deployments.

## Implemented APIs

- `POST /api/auth/register-tenant` creates a company, its administrator identity and membership.
- `POST /api/auth/login` authenticates using company URL, email and password.
- `POST /api/auth/refresh` rotates the HttpOnly refresh-token cookie; `POST /api/auth/logout` revokes the current refresh token.
- `/api/organization/current` reads and updates the company profile; `/members` manages existing MyBuddy accounts and company roles.
- `/api/employees` supports tenant-scoped listing, filtering, pagination and employee CRUD/status history.
- `/api/attendance` supports manager-recorded daily attendance, corrections and date-range summaries, separate from hourly work check-ins.
- `/api/employees/{id}/documents` supports tenant-scoped PDF, PNG and JPEG files (10 MiB limit).

Role permissions are derived from active tenant membership. The API resolves tenant ID from the signed access token; organization and employee requests never accept a tenant ID. Database query filters and tenant-qualified indexes/FKs provide additional isolation. Only an email-verified MyBuddy account can be added as a company member. Email verification and invitation delivery are not implemented yet, so member enrollment is intentionally unavailable until a trusted email-verification flow is configured. At least one active administrator must remain. Employees are soft-deleted; status changes are retained in history.

## Security and production scope

The current authentication is local password authentication only; Microsoft Entra ID is not wired up. This milestone does not include email verification, password recovery, MFA, invite/member-administration flows, external object storage, malware scanning, distributed rate limiting, database readiness checks, or an audit log. Local file storage is suitable only for development or a single-host deployment with protected persistent storage; configure an approved private object store before scaling out. Configure HTTPS, production secrets, database backups, monitoring and security controls before deployment. `/health` is liveness only.

## Build and test

```sh
dotnet build MyBuddy.sln
dotnet test MyBuddy.sln
cd frontend/mybuddy-web
npm run build
npm test -- --watch=false
```

See [architecture](docs/Architecture/README.md), [database](docs/Database/README.md), [API](docs/API/README.md), and [progress](docs/Development/Progress.md) for design boundaries and next steps.
