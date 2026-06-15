namespace dotnetapp.Configuration;

/// <summary>
/// Strongly-typed options bound to the <c>Cors</c> section of application configuration.
/// Holds the list of origins permitted to call the API; validated at startup so a misconfigured
/// Production environment fails fast rather than silently accepting wildcard or empty origins.
/// </summary>
public sealed class CorsOptions
{
    public const string SectionName = "Cors";

    public string[] AllowedOrigins { get; init; } = Array.Empty<string>();
}
