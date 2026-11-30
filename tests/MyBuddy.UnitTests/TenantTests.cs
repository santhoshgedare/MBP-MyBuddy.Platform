using MyBuddy.Domain.Organizations;

namespace MyBuddy.UnitTests;

public class TenantTests
{
    [Fact]
    public void Tenant_NormalizesIdentifiersAndRecordsAudit()
    {
        var tenant = new Tenant("  Example Company  ", "  EXAMPLE-1  ", " administrator ");

        Assert.NotEqual(Guid.Empty, tenant.Id);
        Assert.Equal("Example Company", tenant.Name);
        Assert.Equal("example-1", tenant.Slug);
        Assert.Equal("administrator", tenant.CreatedBy);
        Assert.Equal(TimeSpan.Zero, tenant.CreatedAtUtc.Offset);
        Assert.True(tenant.IsActive);
    }

    [Theory]
    [InlineData("")]
    [InlineData("-example")]
    [InlineData("example-")]
    [InlineData("example.com")]
    [InlineData("ex ample")]
    public void Tenant_RejectsInvalidSlugs(string slug)
    {
        Assert.Throws<ArgumentException>(() => new Tenant("Example", slug, "admin"));
    }

    [Fact]
    public void Rename_ValidatesBeforeChangingStateAndRecordsAudit()
    {
        var tenant = new Tenant("Example", "example", "admin");
        Assert.Throws<ArgumentException>(() => tenant.Rename("Changed", " "));
        Assert.Equal("Example", tenant.Name);

        tenant.Rename(" New name ", "editor");
        Assert.Equal("New name", tenant.Name);
        Assert.Equal("editor", tenant.UpdatedBy);
        Assert.Equal(TimeSpan.Zero, tenant.UpdatedAtUtc!.Value.Offset);
    }

    [Fact]
    public void TenantMembership_TracksRoleAndDeactivationWithAudit()
    {
        var membership = new TenantMembership(Guid.NewGuid(), Guid.NewGuid(), TenantRole.Employee, "admin");

        Assert.True(membership.IsActive);
        Assert.Equal(TenantRole.Employee, membership.Role);
        Assert.Equal(TimeSpan.Zero, membership.CreatedAtUtc.Offset);

        membership.ChangeRole(TenantRole.Manager, "admin");
        membership.Deactivate("admin");

        Assert.False(membership.IsActive);
        Assert.Equal(TenantRole.Manager, membership.Role);
        Assert.Equal("admin", membership.UpdatedBy);
        Assert.Equal(TimeSpan.Zero, membership.UpdatedAtUtc!.Value.Offset);

        membership.Activate(TenantRole.Employee, "admin");
        Assert.True(membership.IsActive);
        Assert.Equal(TenantRole.Employee, membership.Role);
    }

    [Fact]
    public void TenantMembership_RejectsEmptyIdentifiersAndInvalidRoles()
    {
        Assert.Throws<ArgumentException>(() =>
            new TenantMembership(Guid.Empty, Guid.NewGuid(), TenantRole.Employee, "admin"));
        Assert.Throws<ArgumentException>(() =>
            new TenantMembership(Guid.NewGuid(), Guid.Empty, TenantRole.Employee, "admin"));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new TenantMembership(Guid.NewGuid(), Guid.NewGuid(), (TenantRole)99, "admin"));
    }
}
