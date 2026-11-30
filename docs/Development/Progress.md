# Development progress

## Phase 1 — Foundation

- .NET 10 solution with Domain, Application, Infrastructure and API projects and dependency references.
- EF Core SQL Server registration with environment-based connection string configuration; no entities or migrations yet.
- API liveness endpoint and integration tests.
- Angular 22 application with Material, responsive shell, navigation and light/dark toggle.
- Setup and architecture documentation.

## Next

1. Design and implement Phase 2 tenant, identity and authorization foundations, including migrations and reference data.
2. Implement Employee Management only after tenant isolation and authentication are in place.
3. Add attendance, leave and work check-ins in subsequent phases, keeping attendance and work updates independent.

No business modules, JWT/refresh token flows, tenant isolation or database readiness check are implemented in Phase 1.
