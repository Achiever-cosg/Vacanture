namespace dotnetapp.Dtos;

/// <summary>
/// Response payload returned by review read endpoints.
/// Includes <see cref="UserName"/> denormalized from the joined <c>User</c>
/// so clients can display the reviewer's name without a second request.
/// </summary>
public sealed record ReviewResponse
{
    public required int ReviewId { get; init; }

    public required string Subject { get; init; }

    public required string Body { get; init; }

    public required int Rating { get; init; }

    public required DateTime DateCreated { get; init; }

    public required long UserId { get; init; }

    public required string UserName { get; init; }
}
