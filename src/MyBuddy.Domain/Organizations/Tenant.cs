namespace MyBuddy.Domain.Organizations;

public sealed class Tenant
{
    private Tenant() { }

    public Tenant(string name, string slug, string createdBy)
    {
        Name = ValidateName(name);
        Slug = ValidateSlug(slug);
        CreatedBy = ValidateActor(createdBy);
        Id = Guid.NewGuid();
        CreatedAtUtc = DateTimeOffset.UtcNow;
        IsActive = true;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string CreatedBy { get; private set; } = null!;
    public DateTimeOffset? UpdatedAtUtc { get; private set; }
    public string? UpdatedBy { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public void Rename(string name, string updatedBy)
    {
        var validatedName = ValidateName(name);
        var actor = ValidateActor(updatedBy);
        Name = validatedName;
        UpdatedBy = actor;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    private static string ValidateName(string value)
    {
        var name = value?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 200)
            throw new ArgumentException("A name of at most 200 characters is required.", nameof(value));
        return name;
    }

    private static string ValidateSlug(string value)
    {
        var slug = value?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(slug) || slug.Length > 64 ||
            slug[0] == '-' || slug[^1] == '-' ||
            slug.Any(c => !(c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-')))
            throw new ArgumentException("A slug of up to 64 lowercase letters, digits or hyphens is required.", nameof(value));
        return slug;
    }

    private static string ValidateActor(string value)
    {
        var actor = value?.Trim();
        if (string.IsNullOrEmpty(actor) || actor.Length > 128)
            throw new ArgumentException("An actor of at most 128 characters is required.", nameof(value));
        return actor;
    }
}
