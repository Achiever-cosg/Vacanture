namespace dotnetapp.Dtos;

public sealed record UserResponse
{
    public required long UserId { get; init; }

    public required string Email { get; init; }

    public required string UserName { get; init; }

    public required string MobileNumber { get; init; }

    public required string UserRole { get; init; }
}
