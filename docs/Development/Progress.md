# Development progress

## Phase 1 — Foundation (complete)

- .NET 10 solution with Domain, Application, Infrastructure and API projects.
- EF Core SQL Server configuration, environment-based connection strings and initial `Organization.Tenants` migration.
- API liveness endpoint and integration tests.
- Angular 22 / Material responsive shell with light/dark theme.
- Setup, architecture and progress documentation.

## Phase 2 — Database and security (initial milestone complete)

- ASP.NET Core Identity with password hashing, strong password requirements, unique email, lockout and failed-login lockout.
- Company registration, tenant membership, administrator/manager/employee roles, permission claims, tenant-scoped JWT access tokens and rotating refresh-token families.
- Refresh tokens are SHA-256 hashed in SQL Server and exposed to the browser only as HttpOnly, SameSite=Strict cookies.
- Authentication endpoints are rate limited. Employee authorization and tenant identity come from signed server-side membership claims.
- SQL Server migrations define `Identity` and `Organization` tables; the tenant directory's unique slug and membership constraints are in place.
- Organization settings support tenant profile reads/renames and company member listing, role changes and deactivation. Adding members is restricted to email-verified accounts; because email verification and invitation delivery are not implemented, enrollment requires a trusted verification process outside this application. SQL Server serializable membership updates and row versions protect concurrent changes; the last active administrator cannot be removed.
- Not included: Entra ID, in-app email verification/invitations, recovery, MFA, email delivery, audit logging, or production-ready distributed rate limiting.

## Phase 3 — Employee Management (initial functional module complete)

- Tenant-scoped employee profiles, configurable department/designation fields, employment type, manager relationship, status history, soft deletion, UTC audit data and optimistic concurrency.
- Unique employee IDs and email addresses within a tenant; tenant-qualified foreign keys prevent cross-company manager links.
- Authenticated API endpoints for CRUD, status changes, filtered search, pagination and PDF/PNG/JPEG document operations.
- File content signature checks, 10 MiB limit and local private storage outside the web root.
- Angular lazy-loaded login/registration, employee directory, filters, profile details, edit/create forms, status history, document upload/download and responsive states.
- API/database schema and unit tests cover JWT claims, tenant filtering, migration shape and domain behavior.
- Not included: invite flows, document malware scanning/object storage, audit log, or manager-team reporting.

## Phase 4 — Attendance (initial functional module complete)

- Tenant-scoped manager-maintained daily attendance records, unique per employee/business date and concurrency checked.
- Statuses for present, absent, leave and holiday; present records may include UTC shift arrival/departure times, with validation and correction audit.
- API supports date-range filtering (up to 31 days), pagination, employee/status filters and summary counts; administrator/manager permissions only.
- Angular attendance register supports recording and correcting attendance; work-hour/task check-ins remain a separate future module.
- Employee profiles are not linked to login identities, so self-service attendance is intentionally not exposed.

## Validation

- `dotnet build MyBuddy.sln`: passes.
- `dotnet test MyBuddy.sln`: passes (15 unit tests, 9 integration tests).
- `npm run build`: passes.
- `npm test -- --watch=false`: passes (4 tests).
- `dotnet ef migrations has-pending-model-changes`: reports no pending model changes.
- Organization and attendance API endpoints require tenant-scoped permission claims; auth remains membership-derived.
- Local smoke test: `/health` returns `Healthy`; unauthenticated `/api/employees` and `/api/attendance` return `401`; browser login form submits and displays a clear service error when SQL Server is unavailable.
- SQL Server is unavailable in the development environment; migration scripts and EF model are tested without applying against a live database.

## Next

1. Apply migrations and verify auth, employee and organization flows end-to-end against configured SQL Server; this environment has no SQL Server.
2. Add secure in-app email verification/invitations, recovery and member account lifecycle before enabling self-service member enrollment.
3. Add a verified employee/account link if employee self-service attendance is required; add shift schedules and timezone policy before schedule-aware late/early reporting.
