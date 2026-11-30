namespace MyBuddy.Application.Security;

public interface ICurrentTenantContext
{
    Guid? TenantId { get; }
    Guid? UserId { get; }
    string? TenantSlug { get; }

    string ActorId => UserId?.ToString() ?? throw new InvalidOperationException("An authenticated user is required.");
}
