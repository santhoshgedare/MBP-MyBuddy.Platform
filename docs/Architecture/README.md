# Architecture

MyBuddy evolves as a modular monolith with a .NET API and an Angular client. The foundation, local identity and tenant membership, and initial employee-management module are implemented; other workforce modules and production operations remain future work.

## Dependency direction

- **Domain** has no project or external package dependencies.
- **Application** references Domain and owns use cases, request contracts, validators and persistence/storage abstractions.
- **Infrastructure** references Application and Domain and owns EF Core/SQL Server, Identity, token persistence and local file storage implementations.
- **API** references Application and Infrastructure and composes dependencies, authentication, rate limiting, and HTTP endpoints.

The EF model is split into `Organization`, `Identity`, and `Employee` schemas. Identity uses ASP.NET Core Identity password hashing and lockout, tenant memberships, signed short-lived JWT access tokens, and rotating opaque refresh tokens whose SHA-256 hashes are persisted. Refresh tokens are delivered only through an HttpOnly, SameSite=Strict cookie. API permissions and tenant ID are derived from signed claims created from active server-side membership; no tenant ID is accepted in employee API input. Refresh-token reuse revokes the token family.

`MyBuddyDbContext` applies tenant query filters to employee, status-history and document data. Employee foreign keys include TenantId where applicable, and unique employee number/email constraints are tenant-qualified. SQL Server row versions detect concurrent employee and refresh-token changes. `/health` is process liveness only and does not check SQL Server connectivity or readiness.

The first Employee API supports create/read/update/soft-delete, status history, reporting managers, filtered pagination, and protected document upload/download/delete. Document uploads are restricted to PDF/PNG/JPEG, checked against file signatures, capped at 10 MiB, and stored outside the web root. The current local storage adapter is for development/single-host use, not a horizontally scaled SaaS deployment.

Organization management exposes the current tenant profile and membership administration. Administrators can rename their company, add existing email-verified MyBuddy accounts to the tenant, change roles, and deactivate membership. Tenant URL slugs remain immutable; invitation and email verification are not implemented, so enrollment is restricted to accounts verified through a trusted process. Membership changes use SQL Server serializable transactions and row versions, and the final active administrator cannot be demoted or removed.

## Attendance

Tenant isolation is based on membership claims signed into access tokens and enforced again with current-tenant query filters and relational constraints. Changing or revoking a membership prevents new tokens but existing access tokens remain usable until their short expiry. Role-to-permission mapping currently uses a small code-owned enum; organization membership administration exists, while invitation and email workflows remain future work.

Attendance is a manager-maintained daily register for an employee and company business date, with an optional UTC shift arrival and departure. Employee records are not linked to login accounts, so self-service punches are not available. Attendance is tenant-filtered, concurrency checked and unique by tenant/employee/date. Hourly project/task work check-ins remain a separate future process; attendance times are not timesheets.

External integrations, background jobs, notifications and real-time features are future work; no Zoho integration is included. Production follow-ups include Entra ID, email verification and password recovery, MFA, audit logging, durable private object storage with malware scanning, distributed throttling, operational health checks, and backup/recovery. Do not deploy without production security review and platform hardening.
