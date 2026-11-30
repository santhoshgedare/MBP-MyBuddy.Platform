using Microsoft.EntityFrameworkCore;
using MyBuddy.Domain.Organizations;

namespace MyBuddy.Infrastructure;

public sealed class MyBuddyDbContext(DbContextOptions<MyBuddyDbContext> options) : DbContext(options)
{
    public DbSet<Tenant> Tenants => Set<Tenant>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var tenant = modelBuilder.Entity<Tenant>();
        tenant.ToTable("Tenants", "Organization");
        tenant.HasKey(t => t.Id);
        tenant.Property(t => t.Name).HasMaxLength(200).IsRequired();
        tenant.Property(t => t.Slug).HasMaxLength(64).IsUnicode(false).IsRequired();
        tenant.HasIndex(t => t.Slug).IsUnique();
        tenant.Property(t => t.CreatedBy).HasMaxLength(128).IsRequired();
        tenant.Property(t => t.UpdatedBy).HasMaxLength(128);
    }
}
