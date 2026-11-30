# API reference

The ASP.NET Core API exposes JSON endpoints under `/api`. The Angular development server proxies the same path to `http://localhost:5210`.

## Authentication

`POST /api/auth/register-tenant`

```json
{
  "companyName": "Example Company",
  "tenantSlug": "example",
  "email": "admin@example.com",
  "password": "A-long-password-with-symbol-123",
  "firstName": "Alex",
  "lastName": "Admin"
}
```

`POST /api/auth/login` takes `tenantSlug`, `email`, and `password`. Both endpoints return an access token and tenant/role metadata in JSON. The refresh token is never included in JSON; it is set in an HttpOnly, SameSite=Strict cookie.

- `POST /api/auth/refresh` rotates the refresh cookie and returns a new access token.
- `POST /api/auth/logout` revokes the current token and clears the cookie; it requires a valid access token.

Authentication endpoints are limited to 10 requests per client IP per minute. Configure a signing key of at least 32 UTF-8 bytes with `Authentication__Jwt__SigningKey`.

## Organization

Organization routes require an active tenant membership with the `organization:read` or `organization:manage` permission. Tenant ID is derived from the authenticated token.

| Method | Path | Permission | Purpose |
|---|---|---|---|
| `GET` | `/api/organization/current` | `organization:read` | Read company name, URL slug and status. |
| `PUT` | `/api/organization/current` | `organization:manage` | Rename the company; the URL slug is immutable. |
| `GET` | `/api/organization/current/members` | `organization:read` | List active and deactivated company memberships. |
| `POST` | `/api/organization/current/members` | `organization:manage` | Add an existing MyBuddy account by email and assign a company role. |
| `PUT` | `/api/organization/current/members/{membershipId}/role` | `organization:manage` | Change a tenant-specific role. |
| `DELETE` | `/api/organization/current/members/{membershipId}` | `organization:manage` | Deactivate membership without deleting the global account. |

An account must already exist and have a verified email before it can join a company. Invitation delivery and email verification are not implemented, so this endpoint accepts only accounts verified through a trusted process. The last active administrator cannot be demoted or removed. Membership conflicts and last-administrator protection return `409`.

## Employees

All employee endpoints require a valid access token with the required tenant role and permission. The API derives tenant ID from the token; request bodies do not include tenant IDs.

| Method | Path | Permission | Purpose |
|---|---|---|---|
| `GET` | `/api/employees?search=&status=&department=&page=1&pageSize=25` | `employees:read` | Search, filter and page current-tenant profiles. Page size is capped at 100. |
| `POST` | `/api/employees` | `employees:write` | Create an employee and initial status-history entry. |
| `GET` | `/api/employees/{id}` | `employees:read` | Read profile, status history and document metadata. |
| `PUT` | `/api/employees/{id}` | `employees:write` | Update profile and reporting manager. |
| `PUT` | `/api/employees/{id}/status` | `employees:write` | Change status with a required reason. |
| `DELETE` | `/api/employees/{id}` | `employees:write` | Soft delete from the active directory. |
| `POST` | `/api/employees/{id}/documents` | `employees:write` | Upload one PDF, PNG or JPEG up to 10 MiB. |
| `GET` | `/api/employees/{employeeId}/documents/{documentId}` | `employees:read` | Download a tenant-scoped attachment. |
| `DELETE` | `/api/employees/{employeeId}/documents/{documentId}` | `employees:write` | Delete attachment metadata and file. |

Request validation failures return `400` problem details with field errors. Unauthenticated requests return `401`, insufficient permission returns `403`, inaccessible or missing employee records return `404`, uniqueness/concurrency conflicts return `409`, and rate-limited requests return `429`.

Employee enum values use their string names, for example `"FullTime"` and `"Active"`.

## Attendance

Attendance routes require an active administrator or manager with `attendance:read` or `attendance:write`. Attendance is recorded and corrected by managers; employee accounts are not linked to employee profiles yet, so self-service punches are not available.

| Method | Path | Permission | Purpose |
|---|---|---|---|
| `GET` | `/api/attendance?fromDate=2026-11-01&toDate=2026-11-30&page=1&pageSize=50` | `attendance:read` | List a date range (maximum 31 days), with optional employee and status filters, pagination and summary counts. |
| `POST` | `/api/attendance` | `attendance:write` | Record an employee's daily status and optional shift check-in/check-out times. |
| `PUT` | `/api/attendance/{id}` | `attendance:write` | Correct status, shift times or note; employee and attendance date are immutable. |

Attendance statuses are `Present`, `Absent`, `Leave` and `Holiday`. Only present records may include check-in/out times; check-out requires a later check-in. Time inputs are normalized to UTC. The date is the company's business date as selected by the manager. This tracks daily attendance and shift arrival/departure only; hourly project/task work check-ins are a separate future module. Duplicate records for one employee and date return `409`.

## Response conventions

Successful reads and writes return JSON DTOs; creates return `201` with a `Location` header, deletes return `204`. The API does not expose EF entities as request/response contracts. No generated OpenAPI document is configured yet.
