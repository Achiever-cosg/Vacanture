namespace dotnetapp.Dtos;

/// <summary>
/// Public projection of a user account. Deliberately excludes the password hash
/// so this shape can never leak credential material out of the API surface.
/// </summary>
public sealed record UserResponse
{
    public required long UserId { get; init; }

    public required string Email { get; init; }

    public required string UserName { get; init; }

    public required string MobileNumber { get; init; }

    public required string UserRole { get; init; }
}
