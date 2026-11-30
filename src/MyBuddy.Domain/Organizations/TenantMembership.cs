namespace MyBuddy.Domain.Organizations;

public enum TenantRole
{
    Administrator,
    Manager,
    Employee
}

public sealed class TenantMembership
{
    private TenantMembership() { }

    public TenantMembership(Guid tenantId, Guid userId, TenantRole role, string createdBy)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("A tenant is required.", nameof(tenantId));
        if (userId == Guid.Empty)
            throw new ArgumentException("A user is required.", nameof(userId));
        if (!Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(nameof(role));

        TenantId = tenantId;
        UserId = userId;
        Role = role;
        CreatedBy = ValidateActor(createdBy);
        Id = Guid.NewGuid();
        CreatedAtUtc = DateTimeOffset.UtcNow;
        IsActive = true;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public TenantRole Role { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string CreatedBy { get; private set; } = null!;
    public DateTimeOffset? UpdatedAtUtc { get; private set; }
    public string? UpdatedBy { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public void ChangeRole(TenantRole role, string updatedBy)
    {
        if (!Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(nameof(role));
        var actor = ValidateActor(updatedBy);
        Role = role;
        UpdatedBy = actor;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Activate(TenantRole role, string updatedBy)
    {
        if (!Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(nameof(role));
        var actor = ValidateActor(updatedBy);
        Role = role;
        IsActive = true;
        UpdatedBy = actor;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Deactivate(string updatedBy)
    {
        var actor = ValidateActor(updatedBy);
        IsActive = false;
        UpdatedBy = actor;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    private static string ValidateActor(string value)
    {
        var actor = value?.Trim();
        if (string.IsNullOrEmpty(actor) || actor.Length > 128)
            throw new ArgumentException("An actor of at most 128 characters is required.", nameof(value));
        return actor;
    }
}
