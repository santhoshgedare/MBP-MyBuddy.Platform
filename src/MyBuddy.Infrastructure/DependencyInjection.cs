using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using MyBuddy.Application.Attendance;
using MyBuddy.Application.Authentication;
using MyBuddy.Application.Employees;
using MyBuddy.Application.Organizations;
using MyBuddy.Infrastructure.Authentication;
using MyBuddy.Infrastructure.Attendance;
using MyBuddy.Infrastructure.Employees;
using MyBuddy.Infrastructure.Identity;
using MyBuddy.Infrastructure.Organizations;

namespace MyBuddy.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<MyBuddyDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("MyBuddy")
                ?? throw new InvalidOperationException("ConnectionStrings:MyBuddy is not configured.");
            options.UseSqlServer(connectionString);
        });

        services.AddIdentityCore<MyBuddyUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<MyBuddyDbContext>()
            .AddSignInManager();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(options => options.IsValid(),
                "JWT signing key must contain at least 32 UTF-8 bytes and token lifetimes must be valid.");
        services.AddValidatorsFromAssemblyContaining<RegisterTenantRequestValidator>();
        services.AddSingleton<JwtTokenIssuer>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IEmployeeDocumentService, EmployeeDocumentService>();
        services.AddSingleton<IEmployeeDocumentStorage, LocalEmployeeDocumentStorage>();
        services.AddScoped<IAttendanceRepository, AttendanceRepository>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<IOrganizationService, OrganizationService>();

        return services;
    }
}
