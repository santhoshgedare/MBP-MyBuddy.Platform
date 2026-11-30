using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;
using MyBuddy.Application.Authentication;
using MyBuddy.Domain.Organizations;
using MyBuddy.Infrastructure.Identity;

namespace MyBuddy.Infrastructure.Authentication;

public sealed class JwtTokenIssuer(IOptions<JwtOptions> options)
{
    public IssuedAuthTokens Issue(
        Guid userId,
        string email,
        string firstName,
        string lastName,
        Guid tenantId,
        string tenantSlug,
        TenantRole role,
        Guid? familyId = null)
    {
        var settings = options.Value;
        if (!settings.IsValid())
            throw new InvalidOperationException(
                "Authentication:Jwt:SigningKey must contain at least 32 UTF-8 bytes and token lifetimes must be valid.");

        var now = DateTimeOffset.UtcNow;
        var accessExpiresAt = now.AddMinutes(settings.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(ClaimTypes.Email, email),
            new(ClaimTypes.GivenName, firstName),
            new(ClaimTypes.Surname, lastName),
            new("tenant_id", tenantId.ToString()),
            new("tenant_slug", tenantSlug),
            new(ClaimTypes.Role, role.ToString())
        };
        claims.AddRange(MyBuddyPermissions.ForRole(role).Select(permission => new Claim("permission", permission)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            settings.Issuer,
            settings.Audience,
            claims,
            now.UtcDateTime,
            accessExpiresAt.UtcDateTime,
            credentials);

        var rawRefreshToken = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));
        var refreshExpiresAt = now.AddDays(settings.RefreshTokenDays);
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawRefreshToken)));
        var refreshToken = new RefreshToken(
            tokenHash,
            userId,
            tenantId,
            familyId ?? Guid.NewGuid(),
            refreshExpiresAt);

        return new IssuedAuthTokens(
            new AuthTokens(
                new JwtSecurityTokenHandler().WriteToken(token),
                accessExpiresAt,
                refreshExpiresAt,
                tenantId,
                tenantSlug,
                role),
            rawRefreshToken,
            refreshToken);
    }

    public static string HashRefreshToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

public sealed record IssuedAuthTokens(AuthTokens Response, string RawRefreshToken, RefreshToken RefreshToken);
