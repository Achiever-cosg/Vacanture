namespace dotnetapp.Dtos;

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
