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
}
