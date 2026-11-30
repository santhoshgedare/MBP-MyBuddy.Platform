# Architecture

MyBuddy is intended to evolve as a modular monolith with a .NET API and an Angular client. The current implementation is a foundation, not a completed SaaS platform.

## Dependency direction

- **Domain** has no project or external package dependencies.
- **Application** references Domain and will own use cases and persistence contracts.
- **Infrastructure** references Application and Domain and owns EF Core/SQL Server implementation.
- **API** references Application and Infrastructure and composes dependencies.

The infrastructure registration adds `MyBuddyDbContext`; the connection string comes from `ConnectionStrings:MyBuddy` via the standard ASP.NET Core configuration providers. The initial migration creates a tenant directory in `Organization.Tenants` with a unique normalized slug and UTC audit timestamps. There are no tenant endpoints or tenant-owned business entities yet. `/health` is a process liveness endpoint, not a SQL Server connectivity or readiness check.

## Next boundaries

Phase 2 must establish identity, authentication, authorization and tenant isolation before tenant data or employee functionality is exposed. The tenant directory alone does not provide isolation or authorization. Tenant identity must be derived from authenticated server-side authorization, never trusted from client input. Tenant-scoped indexes and constraints, auditing, migrations and reference data will be designed with those entities.

Attendance and hourly work check-ins are separate processes. External integrations, background jobs, notifications and real-time features are future work; no Zoho integration is included. The Angular shell labels planned capabilities instead of presenting them as functional.
