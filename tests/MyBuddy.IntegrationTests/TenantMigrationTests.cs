using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MyBuddy.Domain.Attendance;
using MyBuddy.Domain.Organizations;
using MyBuddy.Infrastructure.Identity;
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
        var tenantRowVersion = entity.FindProperty(nameof(Tenant.RowVersion))!;
        Assert.True(tenantRowVersion.IsConcurrencyToken);
        Assert.Equal(Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAddOrUpdate, tenantRowVersion.ValueGenerated);
        var membership = db.Model.FindEntityType(typeof(TenantMembership))!;
        Assert.Contains(membership.GetIndexes(), i => i.IsUnique &&
            i.Properties.Select(p => p.Name).SequenceEqual([nameof(TenantMembership.TenantId), nameof(TenantMembership.UserId)]));
        var membershipRowVersion = membership.FindProperty(nameof(TenantMembership.RowVersion))!;
        Assert.True(membershipRowVersion.IsConcurrencyToken);
        Assert.Equal(Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAddOrUpdate, membershipRowVersion.ValueGenerated);
        var attendance = db.Model.FindEntityType(typeof(AttendanceRecord))!;
        Assert.Equal("Attendance", attendance.GetSchema());
        Assert.True(attendance.FindProperty(nameof(AttendanceRecord.RowVersion))!.IsConcurrencyToken);
        Assert.Contains(attendance.GetIndexes(), index => index.IsUnique &&
            index.Properties.Select(property => property.Name).SequenceEqual(
                [nameof(AttendanceRecord.TenantId), nameof(AttendanceRecord.EmployeeId), nameof(AttendanceRecord.WorkDate)]));
        Assert.NotEmpty(attendance.GetDeclaredQueryFilters());
        var refreshTokens = db.Model.FindEntityType(typeof(RefreshToken))!;
        Assert.Contains(refreshTokens.GetIndexes(), i => i.IsUnique &&
            i.Properties.Single().Name == nameof(RefreshToken.TokenHash));
        var user = db.Model.FindEntityType(typeof(MyBuddyUser))!;
        Assert.Contains(user.GetIndexes(), i => i.IsUnique &&
            i.Properties.Single().Name == nameof(MyBuddyUser.NormalizedEmail));
        Assert.False(db.Database.HasPendingModelChanges());

        var script = db.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
        Assert.Contains("CREATE TABLE [Organization].[Tenants]", script);
        Assert.Contains("CREATE UNIQUE INDEX [IX_Tenants_Slug]", script);
        Assert.Contains("[CreatedAtUtc] datetimeoffset NOT NULL", script);
        Assert.Contains("CREATE TABLE [Identity].[Users]", script);
        Assert.Contains("CREATE TABLE [Identity].[RefreshTokens]", script);
        Assert.Contains("CREATE UNIQUE INDEX [EmailIndex]", script);
        Assert.Contains("CREATE TABLE [Identity].[TenantMemberships]", script);
        Assert.Contains("[RowVersion] rowversion NOT NULL", script);
        Assert.Contains("CREATE TABLE [Attendance].[AttendanceRecords]", script);
        Assert.Contains("IX_AttendanceRecords_TenantId_EmployeeId_WorkDate", script);
        Assert.Contains("CREATE TABLE [Employee].[Employees]", script);
        Assert.Contains("CREATE TABLE [Employee].[EmployeeStatusHistory]", script);
        Assert.Contains("CREATE TABLE [Employee].[EmployeeDocuments]", script);
        Assert.Contains("IX_Employees_TenantId_NormalizedEmail", script);
        Assert.Contains("FK_Employees_Employees_ManagerId_TenantId", script);
    }
}
