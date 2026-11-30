using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using MyBuddy.Application.Security;
using MyBuddy.Domain.Attendance;
using MyBuddy.Domain.Employees;
using MyBuddy.Domain.Organizations;
using MyBuddy.Infrastructure.Identity;

namespace MyBuddy.Infrastructure;

public sealed class MyBuddyDbContext(
    DbContextOptions<MyBuddyDbContext> options,
    ICurrentTenantContext? tenantContext = null)
    : IdentityDbContext<MyBuddyUser, IdentityRole<Guid>, Guid>(options)
{
    private Guid? CurrentTenantId => tenantContext?.TenantId;

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantMembership> TenantMemberships => Set<TenantMembership>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<EmployeeStatusHistory> EmployeeStatusHistory => Set<EmployeeStatusHistory>();
    public DbSet<EmployeeDocument> EmployeeDocuments => Set<EmployeeDocument>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var user = modelBuilder.Entity<MyBuddyUser>();
        user.ToTable("Users", "Identity");
        user.Property(u => u.FirstName).HasMaxLength(100).IsRequired();
        user.Property(u => u.LastName).HasMaxLength(100).IsRequired();
        user.HasIndex(u => u.NormalizedEmail)
            .IsUnique()
            .HasDatabaseName("EmailIndex")
            .HasFilter("[NormalizedEmail] IS NOT NULL");
        modelBuilder.Entity<IdentityRole<Guid>>().ToTable("Roles", "Identity");
        modelBuilder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles", "Identity");
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims", "Identity");
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins", "Identity");
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims", "Identity");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens", "Identity");

        var tenant = modelBuilder.Entity<Tenant>();
        tenant.ToTable("Tenants", "Organization");
        tenant.HasKey(t => t.Id);
        tenant.Property(t => t.Name).HasMaxLength(200).IsRequired();
        tenant.Property(t => t.Slug).HasMaxLength(64).IsUnicode(false).IsRequired();
        tenant.HasIndex(t => t.Slug).IsUnique();
        tenant.Property(t => t.CreatedBy).HasMaxLength(128).IsRequired();
        tenant.Property(t => t.UpdatedBy).HasMaxLength(128);
        tenant.Property(t => t.RowVersion).IsRowVersion();

        var membership = modelBuilder.Entity<TenantMembership>();
        membership.ToTable("TenantMemberships", "Identity");
        membership.HasKey(m => m.Id);
        membership.Property(m => m.Role).HasConversion<string>().HasMaxLength(32).IsRequired();
        membership.Property(m => m.CreatedBy).HasMaxLength(128).IsRequired();
        membership.Property(m => m.UpdatedBy).HasMaxLength(128);
        membership.Property(m => m.RowVersion).IsRowVersion();
        membership.HasIndex(m => new { m.TenantId, m.UserId }).IsUnique();
        membership.HasOne<Tenant>().WithMany().HasForeignKey(m => m.TenantId).OnDelete(DeleteBehavior.Restrict);
        membership.HasOne<MyBuddyUser>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);

        var refreshToken = modelBuilder.Entity<RefreshToken>();
        refreshToken.ToTable("RefreshTokens", "Identity");
        refreshToken.HasKey(t => t.Id);
        refreshToken.Property(t => t.TokenHash).HasMaxLength(64).IsUnicode(false).IsRequired();
        refreshToken.Property(t => t.ReplacedByTokenHash).HasMaxLength(64).IsUnicode(false);
        refreshToken.Property(t => t.RowVersion).IsRowVersion();
        refreshToken.HasIndex(t => t.TokenHash).IsUnique();
        refreshToken.HasIndex(t => new { t.UserId, t.TenantId, t.FamilyId });
        refreshToken.HasOne<MyBuddyUser>().WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Restrict);
        refreshToken.HasOne<Tenant>().WithMany().HasForeignKey(t => t.TenantId).OnDelete(DeleteBehavior.Restrict);

        var employee = modelBuilder.Entity<Employee>();
        employee.ToTable("Employees", "Employee");
        employee.HasKey(e => e.Id);
        employee.HasAlternateKey(e => new { e.Id, e.TenantId });
        employee.Property(e => e.EmployeeNumber).HasMaxLength(50).IsUnicode(false).IsRequired();
        employee.Property(e => e.FirstName).HasMaxLength(100).IsRequired();
        employee.Property(e => e.LastName).HasMaxLength(100).IsRequired();
        employee.Property(e => e.Email).HasMaxLength(256).IsRequired();
        employee.Property(e => e.NormalizedEmail).HasMaxLength(256).IsRequired();
        employee.Property(e => e.PhoneNumber).HasMaxLength(32);
        employee.Property(e => e.Department).HasMaxLength(100).IsRequired();
        employee.Property(e => e.Designation).HasMaxLength(100).IsRequired();
        employee.Property(e => e.EmploymentType).HasConversion<string>().HasMaxLength(32).IsRequired();
        employee.Property(e => e.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        employee.Property(e => e.CreatedBy).HasMaxLength(128).IsRequired();
        employee.Property(e => e.UpdatedBy).HasMaxLength(128);
        employee.Property(e => e.RowVersion).IsRowVersion();
        employee.HasIndex(e => new { e.TenantId, e.EmployeeNumber }).IsUnique();
        employee.HasIndex(e => new { e.TenantId, e.NormalizedEmail }).IsUnique();
        employee.HasIndex(e => new { e.TenantId, e.Department });
        employee.HasIndex(e => e.ManagerId);
        employee.HasOne<Tenant>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Restrict);
        employee.HasOne(e => e.Manager)
            .WithMany()
            .HasForeignKey(e => new { e.ManagerId, e.TenantId })
            .HasPrincipalKey(e => new { e.Id, e.TenantId })
            .OnDelete(DeleteBehavior.Restrict);
        employee.HasMany(e => e.StatusHistory)
            .WithOne()
            .HasForeignKey(h => new { h.EmployeeId, h.TenantId })
            .HasPrincipalKey(e => new { e.Id, e.TenantId })
            .OnDelete(DeleteBehavior.Cascade);
        employee.Navigation(e => e.StatusHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
        employee.HasQueryFilter(e =>
            CurrentTenantId != null && e.TenantId == CurrentTenantId && !e.IsDeleted);

        var statusHistory = modelBuilder.Entity<EmployeeStatusHistory>();
        statusHistory.ToTable("EmployeeStatusHistory", "Employee");
        statusHistory.HasKey(h => h.Id);
        statusHistory.Property(h => h.PreviousStatus).HasConversion<string>().HasMaxLength(32);
        statusHistory.Property(h => h.NewStatus).HasConversion<string>().HasMaxLength(32).IsRequired();
        statusHistory.Property(h => h.Reason).HasMaxLength(500).IsRequired();
        statusHistory.Property(h => h.ChangedBy).HasMaxLength(128).IsRequired();
        statusHistory.HasIndex(h => new { h.TenantId, h.EmployeeId, h.ChangedAtUtc });
        statusHistory.HasQueryFilter(h => CurrentTenantId != null && h.TenantId == CurrentTenantId);

        var document = modelBuilder.Entity<EmployeeDocument>();
        document.ToTable("EmployeeDocuments", "Employee");
        document.HasKey(d => d.Id);
        document.Property(d => d.StorageKey).HasMaxLength(256).IsUnicode(false).IsRequired();
        document.Property(d => d.FileName).HasMaxLength(255).IsRequired();
        document.Property(d => d.ContentType).HasMaxLength(100).IsRequired();
        document.Property(d => d.UploadedBy).HasMaxLength(128).IsRequired();
        document.HasIndex(d => new { d.TenantId, d.EmployeeId });
        document.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(d => new { d.EmployeeId, d.TenantId })
            .HasPrincipalKey(e => new { e.Id, e.TenantId })
            .OnDelete(DeleteBehavior.Cascade);
        document.HasQueryFilter(d => CurrentTenantId != null && d.TenantId == CurrentTenantId);

        var attendance = modelBuilder.Entity<AttendanceRecord>();
        attendance.ToTable("AttendanceRecords", "Attendance");
        attendance.HasKey(record => record.Id);
        attendance.HasAlternateKey(record => new { record.Id, record.TenantId });
        attendance.Property(record => record.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        attendance.Property(record => record.Note).HasMaxLength(500);
        attendance.Property(record => record.CreatedBy).HasMaxLength(128).IsRequired();
        attendance.Property(record => record.UpdatedBy).HasMaxLength(128);
        attendance.Property(record => record.RowVersion).IsRowVersion();
        attendance.HasIndex(record => new { record.TenantId, record.EmployeeId, record.WorkDate })
            .IsUnique();
        attendance.HasIndex(record => new { record.TenantId, record.WorkDate, record.Status });
        attendance.HasOne(record => record.Employee)
            .WithMany()
            .HasForeignKey(record => new { record.EmployeeId, record.TenantId })
            .HasPrincipalKey(employee => new { employee.Id, employee.TenantId })
            .OnDelete(DeleteBehavior.Restrict);
        attendance.HasQueryFilter(record =>
            CurrentTenantId != null && record.TenantId == CurrentTenantId);
    }
}
