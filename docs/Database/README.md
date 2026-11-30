# Database model

MyBuddy uses SQL Server with EF Core 10. Tenant-sensitive data is stored with a `TenantId`; tenant ownership comes from the signed-in membership, not from caller-supplied request fields.

## Schemas

| Schema | Tables | Purpose |
|---|---|---|
| `Organization` | `Tenants` | Company name, unique URL slug, activation and audit timestamps. |
| `Identity` | `Users`, `Roles`, `UserRoles`, `UserClaims`, `RoleClaims`, `UserLogins`, `UserTokens` | ASP.NET Core Identity users/password hashes and extension points for external identity. |
| `Identity` | `TenantMemberships` | Unique tenant/user membership with a tenant-level role and audit timestamps. |
| `Identity` | `RefreshTokens` | Hashed opaque refresh token, user/tenant, family, expiry, revocation, replacement hash and row version. |
| `Employee` | `Employees` | Tenant-scoped employee profiles, employment details, manager relationship, soft deletion and concurrency. |
| `Employee` | `EmployeeStatusHistory` | Append-only status transitions and reasons, joined to an employee with a tenant-qualified foreign key. |
| `Employee` | `EmployeeDocuments` | Private storage key and file metadata; binary contents live outside SQL Server. |
| `Attendance` | `AttendanceRecords` | Daily employee status, optional UTC shift arrival/departure times, correction audit and row-version concurrency. |

Leave management, hourly work check-ins, timesheets, notifications and audit-log schemas are future phases.

## Isolation and constraints

- Employee, status-history and document EF queries have current-tenant filters; no current tenant means no employee rows are returned.
- Employee number and normalized email are unique per tenant.
- Employee-manager, employee-history and employee-document relationships include both employee and tenant IDs, preventing cross-tenant references at the database layer.
- Membership is unique per tenant and user; token hashes and company slugs are unique.
- Employee profiles are soft deleted and concurrency checked with SQL Server `rowversion`.
- Attendance is unique per tenant, employee and business date; its employee foreign key includes the tenant ID, and attendance queries use the current-tenant filter.
- Persist UTC `DateTimeOffset` audit values. `DateOnly` represents hire dates without a time-zone component.

## Migrations

The migration chain starts with `InitialTenant`, followed by `IdentityAndTenantAccess`, `EmployeeManagement`, `EmployeeModelAlignment`, `OrganizationManagement`, and `AttendanceManagement`.

```sh
dotnet tool restore
dotnet ef migrations list --project src/MyBuddy.Infrastructure --startup-project src/MyBuddy.Api
dotnet ef database update --project src/MyBuddy.Infrastructure --startup-project src/MyBuddy.Api
```

Set `ConnectionStrings__MyBuddy` in the migration process environment. Applying migrations requires a privileged deployment identity. Never automatically migrate a production database during API startup.

## Storage notes

Employee file metadata is stored in SQL Server; file bytes use the configured private storage adapter. The default local adapter writes under `App_Data/employee-documents`, outside static web content. Use a private, persistent object store with access controls, retention and malware scanning before multi-host production deployment.
