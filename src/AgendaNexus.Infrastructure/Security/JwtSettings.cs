namespace AgendaNexus.Infrastructure.Security;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "AgendaNexus.API";
    public string Audience { get; set; } = "AgendaNexus.Clients";
    public int ExpirationMinutes { get; set; } = 480;
}
