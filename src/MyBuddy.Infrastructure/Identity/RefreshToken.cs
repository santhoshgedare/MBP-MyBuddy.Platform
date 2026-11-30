namespace MyBuddy.Infrastructure.Identity;

public sealed class RefreshToken
{
    private RefreshToken() { }

    public RefreshToken(string tokenHash, Guid userId, Guid tenantId, Guid familyId, DateTimeOffset expiresAtUtc)
    {
        Id = Guid.NewGuid();
        TokenHash = tokenHash;
        UserId = userId;
        TenantId = tenantId;
        FamilyId = familyId;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        ExpiresAtUtc = expiresAtUtc;
    }

    public Guid Id { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public Guid UserId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid FamilyId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public bool IsActiveAt(DateTimeOffset now) => RevokedAtUtc is null && ExpiresAtUtc > now;

    public void Revoke(string? replacedByTokenHash = null)
    {
        RevokedAtUtc ??= DateTimeOffset.UtcNow;
        ReplacedByTokenHash = replacedByTokenHash;
    }
}
