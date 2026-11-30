using System.Security.Claims;
using MyBuddy.Application.Security;

namespace MyBuddy.Api.Authentication;

public sealed class HttpCurrentTenantContext(IHttpContextAccessor httpContextAccessor) : ICurrentTenantContext
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public Guid? TenantId => Guid.TryParse(User?.FindFirstValue("tenant_id"), out var tenantId)
        ? tenantId
        : null;

    public Guid? UserId => Guid.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
        ? userId
        : null;

    public string? TenantSlug => User?.FindFirstValue("tenant_slug");
}
