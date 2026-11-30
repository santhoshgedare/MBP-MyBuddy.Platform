namespace MyBuddy.Infrastructure.Authentication;

public sealed class JwtOptions
{
    public const string SectionName = "Authentication:Jwt";

    public string SigningKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "MyBuddy.Api";
    public string Audience { get; set; } = "MyBuddy.Client";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 30;

    public bool IsValid() =>
        System.Text.Encoding.UTF8.GetByteCount(SigningKey) >= 32 &&
        !string.IsNullOrWhiteSpace(Issuer) &&
        !string.IsNullOrWhiteSpace(Audience) &&
        AccessTokenMinutes is > 0 and <= 60 &&
        RefreshTokenDays is > 0 and <= 90;
}
