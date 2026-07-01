namespace dotnetapp.Dtos;

public sealed record LoginResponse
{
    public required string Token { get; init; }

    public required DateTime ExpiresAtUtc { get; init; }
}
