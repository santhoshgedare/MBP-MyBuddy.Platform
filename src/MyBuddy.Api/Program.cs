using System.Text;
using System.Threading.RateLimiting;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using MyBuddy.Api.Authentication;
using MyBuddy.Api.Attendance;
using MyBuddy.Api.Employees;
using MyBuddy.Api.Organizations;
using MyBuddy.Application.Authentication;
using MyBuddy.Application.Security;
using MyBuddy.Infrastructure;
using MyBuddy.Infrastructure.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentTenantContext, HttpCurrentTenantContext>();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwtConfiguration = builder.Configuration.GetSection(JwtOptions.SectionName);
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtConfiguration["Issuer"] ?? "MyBuddy.Api",
            ValidateAudience = true,
            ValidAudience = jwtConfiguration["Audience"] ?? "MyBuddy.Client",
            ValidateIssuerSigningKey = true,
            IssuerSigningKeyResolver = (_, _, _, _) =>
            {
                var signingKey = jwtConfiguration["SigningKey"];
                return string.IsNullOrEmpty(signingKey)
                    ? []
                    : [new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey))];
            },
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(MyBuddyPermissions.EmployeesRead,
        policy => policy.RequireClaim("permission", MyBuddyPermissions.EmployeesRead));
    options.AddPolicy(MyBuddyPermissions.EmployeesWrite,
        policy => policy.RequireClaim("permission", MyBuddyPermissions.EmployeesWrite));
    options.AddPolicy(MyBuddyPermissions.OrganizationRead,
        policy => policy.RequireClaim("permission", MyBuddyPermissions.OrganizationRead));
    options.AddPolicy(MyBuddyPermissions.OrganizationManage,
        policy => policy.RequireClaim("permission", MyBuddyPermissions.OrganizationManage));
    options.AddPolicy(MyBuddyPermissions.AttendanceRead,
        policy => policy.RequireClaim("permission", MyBuddyPermissions.AttendanceRead));
    options.AddPolicy(MyBuddyPermissions.AttendanceWrite,
        policy => policy.RequireClaim("permission", MyBuddyPermissions.AttendanceWrite));
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapAuthenticationEndpoints();
app.MapEmployeeEndpoints();
app.MapOrganizationEndpoints();
app.MapAttendanceEndpoints();

app.Run();

public partial class Program;
