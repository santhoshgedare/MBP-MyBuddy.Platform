# MyBuddy Platform

MyBuddy is an employee management and workforce productivity platform. This repository contains the Phase 1 foundation and the beginning of Phase 2: a .NET 10 API, an initial tenant directory migration and an Angular 22 application shell. Authentication, tenant isolation, employee management and other business features are not implemented yet. Do not deploy this foundation as a production application.

## Structure

```text
src/
  MyBuddy.Domain/          Domain layer (no dependencies)
  MyBuddy.Application/     Application layer
  MyBuddy.Infrastructure/  EF Core and SQL Server configuration
  MyBuddy.Api/             ASP.NET Core host and liveness endpoint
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
- SQL Server for future persistence features; it is not required for the current shell or liveness endpoint.

## Run locally

From the repository root:

```sh
dotnet restore MyBuddy.sln
dotnet run --project src/MyBuddy.Api --launch-profile http
```

The API listens at `http://localhost:5210`; `GET /health` is a liveness check only and does not check the database. The HTTPS launch profile is also available on port 7180; trust the ASP.NET Core development certificate if using it.

In another terminal:

```sh
cd frontend/mybuddy-web
npm ci
npm start
```

Open `http://localhost:4200`. The shell does not yet call the API. Angular's environment files reserve `/api` as a same-origin API base path; a reverse proxy or development proxy and API routes will be needed when features are added. Never put secrets in frontend environments.

## Database configuration

Provide the SQL Server connection string through a secret store or environment variable, not a checked-in file. For example, set `ConnectionStrings__MyBuddy` in the API process environment to a connection string appropriate for your SQL Server and authentication method. .NET user secrets (`dotnet user-secrets`) are another option for local development after initializing them for the API project. Follow your SQL Server deployment's TLS and credential requirements.

The EF Core context reads the connection string when resolved and fails clearly if none is configured. The initial migration creates only the `Organization.Tenants` directory and its unique slug index; it does not create users or enforce tenant isolation. With SQL Server available and `ConnectionStrings__MyBuddy` configured, apply it from the repository root:

```sh
dotnet tool restore
dotnet ef database update --project src/MyBuddy.Infrastructure --startup-project src/MyBuddy.Api
```

The application does not automatically apply migrations or seed tenants. Use a suitably privileged deployment identity for migrations and a least-privileged identity for the running application.

## Build and test

```sh
dotnet build MyBuddy.sln
dotnet test MyBuddy.sln
cd frontend/mybuddy-web
npm run build
npm test -- --watch=false
```

See [architecture](docs/Architecture/README.md) and [progress](docs/Development/Progress.md) for boundaries and next steps.
