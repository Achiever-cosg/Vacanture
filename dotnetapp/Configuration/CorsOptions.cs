namespace dotnetapp.Configuration;

public sealed class CorsOptions
{
    public const string SectionName = "Cors";

    public bool AllowAllOrigins { get; init; } = false;

    public string[] AllowedOrigins { get; init; } = Array.Empty<string>();
}
