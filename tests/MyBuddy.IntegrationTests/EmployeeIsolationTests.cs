using Microsoft.EntityFrameworkCore;
using MyBuddy.Application.Security;
using MyBuddy.Domain.Employees;
using MyBuddy.Infrastructure;

namespace MyBuddy.IntegrationTests;

public class EmployeeIsolationTests
{
    [Fact]
    public void EmployeeQueries_AreScopedToCurrentTenantAndExcludeSoftDeletedRecords()
    {
        var tenantId = Guid.NewGuid();
        var options = new DbContextOptionsBuilder<MyBuddyDbContext>()
            .UseSqlServer("Server=localhost;Database=MyBuddy;Integrated Security=true")
            .Options;
        using var db = new MyBuddyDbContext(options, new TestTenantContext(tenantId));

        var sql = db.Employees.ToQueryString();

        Assert.Contains(tenantId.ToString(), sql);
        Assert.Contains("[TenantId]", sql);
        Assert.Contains("[IsDeleted] = CAST(0 AS bit)", sql);
    }

    [Fact]
    public void EmployeeModel_UsesTenantScopedUniqueIdentifiersAndManagerRelationship()
    {
        var options = new DbContextOptionsBuilder<MyBuddyDbContext>()
            .UseSqlServer("Server=localhost;Database=MyBuddy;Integrated Security=true")
            .Options;
        using var db = new MyBuddyDbContext(options, new TestTenantContext(Guid.NewGuid()));
        var employee = db.Model.FindEntityType(typeof(Employee))!;

        Assert.Contains(employee.GetIndexes(), index => index.IsUnique &&
            index.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(Employee.TenantId), nameof(Employee.EmployeeNumber)]));
        Assert.Contains(employee.GetIndexes(), index => index.IsUnique &&
            index.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(Employee.TenantId), nameof(Employee.NormalizedEmail)]));
        Assert.Contains(employee.GetForeignKeys(), foreignKey =>
            foreignKey.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(Employee.ManagerId), nameof(Employee.TenantId)]));
    }

    private sealed class TestTenantContext(Guid tenantId) : ICurrentTenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = Guid.NewGuid();
        public string? TenantSlug { get; } = "example";
    }
}
