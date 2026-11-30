using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MyBuddy.Domain.Organizations;
using MyBuddy.Infrastructure;

namespace MyBuddy.IntegrationTests;

public class TenantMigrationTests
{
    [Fact]
    public void Migration_CreatesTenantDirectoryWithUniqueSlug()
    {
        var options = new DbContextOptionsBuilder<MyBuddyDbContext>()
            .UseSqlServer("Server=localhost;Database=MyBuddy;Integrated Security=true")
            .Options;
        using var db = new MyBuddyDbContext(options);
        var entity = db.Model.FindEntityType(typeof(Tenant))!;
        var index = Assert.Single(entity.GetIndexes(), i => i.Properties.Single().Name == nameof(Tenant.Slug));
        Assert.True(index.IsUnique);
        Assert.Equal("Organization", entity.GetSchema());
        Assert.False(db.Database.HasPendingModelChanges());

        var script = db.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
        Assert.Contains("CREATE TABLE [Organization].[Tenants]", script);
        Assert.Contains("CREATE UNIQUE INDEX [IX_Tenants_Slug]", script);
        Assert.Contains("[CreatedAtUtc] datetimeoffset NOT NULL", script);
    }
}
