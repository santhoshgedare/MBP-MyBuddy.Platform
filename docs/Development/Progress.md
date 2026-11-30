# Development progress

## Phase 1 — Foundation

- .NET 10 solution with Domain, Application, Infrastructure and API projects and dependency references.
- EF Core SQL Server registration with environment-based connection string configuration; no entities or migrations yet.
- API liveness endpoint and integration tests.
- Angular 22 application with Material, responsive shell, navigation and light/dark toggle.
- Setup and architecture documentation.

## Phase 2 — In progress

- Added the tenant directory domain model and its first SQL Server migration, including a unique company slug and UTC audit fields.
- Added domain and migration model tests. There are no tenant management endpoints or tenant-owned business data yet.
- Authentication, refresh tokens, authorization, tenant isolation and reference data remain unimplemented; the tenant directory must not be used as an authorization boundary.

## Next

1. Implement Phase 2 identity, authentication, authorization and tenant isolation, including migrations and reference data.
2. Implement Employee Management only after tenant isolation and authentication are in place.
3. Add attendance, leave and work check-ins in subsequent phases, keeping attendance and work updates independent.

No business modules, JWT/refresh token flows, tenant isolation or database readiness check are implemented in Phase 1.
