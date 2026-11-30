using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MyBuddy.Application.Authentication;
using MyBuddy.Domain.Organizations;
using MyBuddy.Infrastructure.Identity;

namespace MyBuddy.Infrastructure.Authentication;

public sealed class AuthenticationService(
    MyBuddyDbContext db,
    UserManager<MyBuddyUser> userManager,
    SignInManager<MyBuddyUser> signInManager,
    JwtTokenIssuer tokenIssuer,
    IValidator<RegisterTenantRequest> registerValidator,
    IValidator<LoginRequest> loginValidator) : IAuthenticationService
{
    public async Task<AuthOperationResult> RegisterTenantAsync(
        RegisterTenantRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await registerValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return AuthOperationResult.Failure(ToValidationErrors(validation));

        var companyName = request.CompanyName.Trim();
        var tenantSlug = request.TenantSlug.Trim().ToLowerInvariant();
        var email = request.Email.Trim();
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();

        if (await db.Tenants.AnyAsync(t => t.Slug == tenantSlug, cancellationToken))
            return Failure("tenantSlug", "This company URL is already in use.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var user = new MyBuddyUser
        {
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName
        };
        var createUser = await userManager.CreateAsync(user, request.Password);
        if (!createUser.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return AuthOperationResult.Failure(ToIdentityErrors(createUser));
        }

        var actorId = user.Id.ToString();
        var tenant = new Tenant(companyName, tenantSlug, actorId);
        db.Tenants.Add(tenant);
        db.TenantMemberships.Add(new TenantMembership(tenant.Id, user.Id, TenantRole.Administrator, actorId));

        var issued = tokenIssuer.Issue(user.Id, email, firstName, lastName, tenant.Id, tenant.Slug, TenantRole.Administrator);
        db.RefreshTokens.Add(issued.RefreshToken);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
        {
            await transaction.RollbackAsync(cancellationToken);
            return Failure("tenantSlug", "This company URL is already in use.");
        }

        return AuthOperationResult.Success(issued.Response, issued.RawRefreshToken);
    }

    public async Task<AuthOperationResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var validation = await loginValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return AuthOperationResult.Unauthorized();

        var tenantSlug = request.TenantSlug.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
            return AuthOperationResult.Unauthorized();

        var passwordCheck = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!passwordCheck.Succeeded || string.IsNullOrWhiteSpace(user.Email))
            return AuthOperationResult.Unauthorized();

        var tenant = await db.Tenants.SingleOrDefaultAsync(
            t => t.Slug == tenantSlug && t.IsActive,
            cancellationToken);
        if (tenant is null)
            return AuthOperationResult.Unauthorized();

        var membership = await db.TenantMemberships.SingleOrDefaultAsync(
            m => m.TenantId == tenant.Id && m.UserId == user.Id && m.IsActive,
            cancellationToken);
        if (membership is null)
            return AuthOperationResult.Unauthorized();

        var issued = tokenIssuer.Issue(
            user.Id, user.Email!, user.FirstName, user.LastName, tenant.Id, tenant.Slug, membership.Role);
        db.RefreshTokens.Add(issued.RefreshToken);
        await db.SaveChangesAsync(cancellationToken);
        return AuthOperationResult.Success(issued.Response, issued.RawRefreshToken);
    }

    public async Task<AuthOperationResult> RefreshAsync(
        RefreshRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken) || request.RefreshToken.Length > 256)
            return AuthOperationResult.Unauthorized();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var tokenHash = JwtTokenIssuer.HashRefreshToken(request.RefreshToken);
        var current = await db.RefreshTokens.SingleOrDefaultAsync(
            t => t.TokenHash == tokenHash,
            cancellationToken);
        if (current is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return AuthOperationResult.Unauthorized();
        }

        if (current.RevokedAtUtc is not null)
        {
            var now = DateTimeOffset.UtcNow;
            await db.RefreshTokens
                .Where(t => t.FamilyId == current.FamilyId && t.RevokedAtUtc == null)
                .ExecuteUpdateAsync(update => update.SetProperty(t => t.RevokedAtUtc, now), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return AuthOperationResult.Unauthorized();
        }

        var tenant = await db.Tenants.SingleOrDefaultAsync(
            t => t.Id == current.TenantId && t.IsActive,
            cancellationToken);
        var membership = await db.TenantMemberships.SingleOrDefaultAsync(
            m => m.TenantId == current.TenantId && m.UserId == current.UserId && m.IsActive,
            cancellationToken);
        var user = await userManager.FindByIdAsync(current.UserId.ToString());
        if (!current.IsActiveAt(DateTimeOffset.UtcNow) || tenant is null || membership is null || user?.Email is null)
        {
            current.Revoke();
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return AuthOperationResult.Unauthorized();
        }

        var issued = tokenIssuer.Issue(
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            tenant.Id,
            tenant.Slug,
            membership.Role,
            current.FamilyId);
        current.Revoke(issued.RefreshToken.TokenHash);
        db.RefreshTokens.Add(issued.RefreshToken);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return AuthOperationResult.Unauthorized();
        }

        return AuthOperationResult.Success(issued.Response, issued.RawRefreshToken);
    }

    public async Task RevokeAsync(
        Guid userId,
        Guid tenantId,
        LogoutRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken) || request.RefreshToken.Length > 256)
            return;

        var tokenHash = JwtTokenIssuer.HashRefreshToken(request.RefreshToken);
        var token = await db.RefreshTokens.SingleOrDefaultAsync(
            t => t.TokenHash == tokenHash && t.UserId == userId && t.TenantId == tenantId,
            cancellationToken);
        if (token is null || token.RevokedAtUtc is not null)
            return;

        token.Revoke();
        await db.SaveChangesAsync(cancellationToken);
    }

    private static IReadOnlyDictionary<string, string[]> ToIdentityErrors(IdentityResult result) =>
        result.Errors
            .GroupBy(error => error.Code.StartsWith("Password", StringComparison.Ordinal) ? "password" : "email")
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.Description).ToArray());

    private static Dictionary<string, string[]> ToValidationErrors(ValidationResult validation) =>
        validation.Errors
            .GroupBy(error => char.ToLowerInvariant(error.PropertyName[0]) + error.PropertyName[1..])
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray());

    private static AuthOperationResult Failure(string key, string message) =>
        AuthOperationResult.Failure(new Dictionary<string, string[]> { [key] = [message] });
}
