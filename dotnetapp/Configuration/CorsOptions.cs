namespace dotnetapp.Configuration;

/// <summary>
/// Strongly-typed options bound to the <c>Cors</c> section of application configuration.
/// In Development, set <c>AllowAllOrigins: true</c> to bypass origin restrictions.
/// In Production, supply an explicit <c>AllowedOrigins</c> list — wildcards are rejected at startup.
/// </summary>
public sealed class CorsOptions
{
    public const string SectionName = "Cors";

    /// <summary>
    /// When <c>true</c>, all origins are permitted. Only respected in Development.
    /// </summary>
    public bool AllowAllOrigins { get; init; } = false;

    /// <summary>
    /// Explicit list of allowed origins. Required in Production when AllowAllOrigins is false.
    /// </summary>
    public string[] AllowedOrigins { get; init; } = Array.Empty<string>();
}
