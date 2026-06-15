namespace dotnetapp.Dtos;

/// <summary>
/// Response payload returned by <c>POST /api/v1/users/login</c> on success.
/// Carries a signed JWT bearer token and its UTC expiry instant.
/// </summary>
public sealed record LoginResponse
{
    public required string Token { get; init; }

    public required DateTime ExpiresAtUtc { get; init; }
}
