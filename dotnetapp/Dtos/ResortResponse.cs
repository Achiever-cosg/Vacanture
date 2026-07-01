namespace dotnetapp.Dtos;

public sealed record ResortResponse
{
    public required long ResortId { get; init; }

    public required string ResortName { get; init; }

    public required string ResortImageUrl { get; init; }

    public required string ResortLocation { get; init; }

    public required string ResortAvailableStatus { get; init; }

    public required long Price { get; init; }

    public required int Capacity { get; init; }

    public string? Description { get; init; }
}
