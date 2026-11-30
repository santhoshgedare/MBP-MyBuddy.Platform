using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;
using MyBuddy.Application.Authentication;

namespace MyBuddy.Api.Authentication;

public static class AuthenticationEndpoints
{
    private const string RefreshCookieName = "mybuddy.refresh";

    public static RouteGroupBuilder MapAuthenticationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/auth").WithTags("Authentication");

        group.MapPost("/register-tenant", async (
            RegisterTenantRequest request,
            IAuthenticationService authentication,
            HttpContext httpContext,
            IHostEnvironment environment,
            CancellationToken cancellationToken) =>
        {
            var result = await authentication.RegisterTenantAsync(request, cancellationToken);
            return ToHttpResult(result, httpContext, environment);
        })
        .AllowAnonymous()
        .RequireRateLimiting("auth");

        group.MapPost("/login", async (
            LoginRequest request,
            IAuthenticationService authentication,
            HttpContext httpContext,
            IHostEnvironment environment,
            CancellationToken cancellationToken) =>
        {
            var result = await authentication.LoginAsync(request, cancellationToken);
            return ToHttpResult(result, httpContext, environment);
        })
        .AllowAnonymous()
        .RequireRateLimiting("auth");

        group.MapPost("/refresh", async (
            IAuthenticationService authentication,
            HttpContext httpContext,
            IHostEnvironment environment,
            CancellationToken cancellationToken) =>
        {
            var refreshToken = httpContext.Request.Cookies[RefreshCookieName] ?? string.Empty;
            var result = await authentication.RefreshAsync(new RefreshRequest(refreshToken), cancellationToken);
            return ToHttpResult(result, httpContext, environment);
        })
        .AllowAnonymous()
        .RequireRateLimiting("auth");

        group.MapPost("/logout", async (
            ClaimsPrincipal user,
            HttpContext httpContext,
            IAuthenticationService authentication,
            IHostEnvironment environment,
            CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
                !Guid.TryParse(user.FindFirstValue("tenant_id"), out var tenantId))
                return Results.Unauthorized();

            var refreshToken = httpContext.Request.Cookies[RefreshCookieName] ?? string.Empty;
            await authentication.RevokeAsync(userId, tenantId, new LogoutRequest(refreshToken), cancellationToken);
            httpContext.Response.Cookies.Delete(RefreshCookieName, GetRefreshCookieOptions(environment));
            return Results.NoContent();
        })
        .RequireAuthorization()
        .RequireRateLimiting("auth");

        return group;
    }

    private static IResult ToHttpResult(
        AuthOperationResult result,
        HttpContext httpContext,
        IHostEnvironment environment)
    {
        if (result.Succeeded)
        {
            httpContext.Response.Cookies.Append(
                RefreshCookieName,
                result.RefreshToken!,
                GetRefreshCookieOptions(environment, result.Tokens!.RefreshTokenExpiresAtUtc));
            return Results.Ok(result.Tokens);
        }
        if (result.Errors is null)
            return Results.Unauthorized();

        return Results.ValidationProblem(new Dictionary<string, string[]>(result.Errors));
    }

    private static CookieOptions GetRefreshCookieOptions(
        IHostEnvironment environment,
        DateTimeOffset? expiresAtUtc = null) =>
        new()
        {
            HttpOnly = true,
            Secure = !environment.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Path = "/api/auth",
            Expires = expiresAtUtc
        };
}
