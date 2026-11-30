using MyBuddy.Domain.Organizations;

namespace MyBuddy.Application.Authentication;

public sealed record RegisterTenantRequest(
    string CompanyName,
    string TenantSlug,
    string Email,
    string Password,
    string FirstName,
    string LastName);

public sealed record LoginRequest(string TenantSlug, string Email, string Password);
public sealed record RefreshRequest(string RefreshToken);
public sealed record LogoutRequest(string RefreshToken);

public sealed record AuthTokens(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    DateTimeOffset RefreshTokenExpiresAtUtc,
    Guid TenantId,
    string TenantSlug,
    TenantRole Role);

public sealed record AuthOperationResult(
    bool Succeeded,
    AuthTokens? Tokens = null,
    string? RefreshToken = null,
    IReadOnlyDictionary<string, string[]>? Errors = null)
{
    public static AuthOperationResult Success(AuthTokens tokens, string refreshToken) =>
        new(true, tokens, refreshToken);
    public static AuthOperationResult Failure(IReadOnlyDictionary<string, string[]> errors) =>
        new(false, null, null, errors);
    public static AuthOperationResult Unauthorized() => new(false);
}

public interface IAuthenticationService
{
    Task<AuthOperationResult> RegisterTenantAsync(RegisterTenantRequest request, CancellationToken cancellationToken);
    Task<AuthOperationResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<AuthOperationResult> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken);
    Task RevokeAsync(Guid userId, Guid tenantId, LogoutRequest request, CancellationToken cancellationToken);
}

public static class MyBuddyPermissions
{
    public const string EmployeesRead = "employees:read";
    public const string EmployeesWrite = "employees:write";
    public const string OrganizationRead = "organization:read";
    public const string OrganizationManage = "organization:manage";
    public const string AttendanceRead = "attendance:read";
    public const string AttendanceWrite = "attendance:write";

    public static IReadOnlyCollection<string> ForRole(TenantRole role) => role switch
    {
        TenantRole.Administrator =>
            [EmployeesRead, EmployeesWrite, OrganizationRead, OrganizationManage, AttendanceRead, AttendanceWrite],
        TenantRole.Manager => [EmployeesRead, EmployeesWrite, OrganizationRead, AttendanceRead, AttendanceWrite],
        TenantRole.Employee => [],
        _ => []
    };
}
