namespace dotnetapp.Configuration;

/// <summary>
/// Strongly-typed options bound to the <c>Jwt</c> section of application configuration.
/// Holds the signing key, issuer, audience, and token lifetime used by
/// <c>JwtTokenService</c> when issuing bearer tokens.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; init; } = "";
    public string Issuer { get; init; } = "";
    public string Audience { get; init; } = "";
    public int ExpiresMinutes { get; init; } = 60;
}
