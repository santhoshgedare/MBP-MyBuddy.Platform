using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MyBuddy.Domain.Organizations;
using MyBuddy.Infrastructure.Authentication;

namespace MyBuddy.IntegrationTests;

public class AuthenticationTokenTests
{
    [Fact]
    public void Issue_ProducesTenantScopedJwtAndPersistsOnlyRefreshTokenHash()
    {
        const string signingKey = "a-long-test-only-signing-key-with-at-least-32-bytes";
        var userId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var issuer = new JwtTokenIssuer(Options.Create(new JwtOptions
        {
            SigningKey = signingKey,
            Issuer = "MyBuddy.Tests",
            Audience = "MyBuddy.Tests.Client"
        }));

        var issued = issuer.Issue(
            userId,
            "manager@example.test",
            "Sam",
            "Manager",
            tenantId,
            "example",
            TenantRole.Manager);
        var principal = new JwtSecurityTokenHandler().ValidateToken(
            issued.Response.AccessToken,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = "MyBuddy.Tests",
                ValidateAudience = true,
                ValidAudience = "MyBuddy.Tests.Client",
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ClockSkew = TimeSpan.Zero
            },
            out _);

        Assert.Equal(userId.ToString(), principal.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.Equal(tenantId.ToString(), principal.FindFirstValue("tenant_id"));
        Assert.Equal("example", principal.FindFirstValue("tenant_slug"));
        Assert.Contains(principal.FindAll("permission"), claim => claim.Value == "employees:read");
        Assert.Contains(principal.FindAll("permission"), claim => claim.Value == "employees:write");
        Assert.Contains(principal.FindAll("permission"), claim => claim.Value == "organization:read");
        Assert.Contains(principal.FindAll("permission"), claim => claim.Value == "attendance:read");
        Assert.Contains(principal.FindAll("permission"), claim => claim.Value == "attendance:write");
        Assert.DoesNotContain(principal.FindAll("permission"), claim => claim.Value == "organization:manage");
        Assert.NotEqual(issued.RawRefreshToken, issued.RefreshToken.TokenHash);
        Assert.Equal(
            JwtTokenIssuer.HashRefreshToken(issued.RawRefreshToken),
            issued.RefreshToken.TokenHash);
    }

    [Fact]
    public void Issue_RejectsMissingOrWeakSigningKey()
    {
        var issuer = new JwtTokenIssuer(Options.Create(new JwtOptions { SigningKey = "too-short" }));

        Assert.Throws<InvalidOperationException>(() => issuer.Issue(
            Guid.NewGuid(),
            "admin@example.test",
            "A",
            "Admin",
            Guid.NewGuid(),
            "example",
            TenantRole.Administrator));
    }
}
