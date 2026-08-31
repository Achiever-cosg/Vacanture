namespace dotnetapp.Dtos;

public sealed record BookingResponse
{
    public required long BookingId { get; init; }

    public required int NoOfPersons { get; init; }

    public required DateTime FromDate { get; init; }

    public required DateTime ToDate { get; init; }

    public required string Status { get; init; }

    public required double TotalPrice { get; init; }

    public required string Address { get; init; }

    public required long UserId { get; init; }

    public required long ResortId { get; init; }

    public required string ResortName { get; init; }
    
    public required string ResortLocation { get; init; }
}
