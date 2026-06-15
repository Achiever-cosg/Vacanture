namespace dotnetapp.Dtos;

/// <summary>
/// Public projection of a <c>Resort</c> aggregate. Deliberately omits the
/// <c>Bookings</c> navigation collection so the API never serialises related
/// bookings as a side effect of returning a resort, which would otherwise leak
/// other users' booking data and create unbounded payload sizes.
/// </summary>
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
