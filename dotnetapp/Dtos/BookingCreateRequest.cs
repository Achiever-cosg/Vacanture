using System.ComponentModel.DataAnnotations;

namespace dotnetapp.Dtos;

public sealed record BookingCreateRequest
{
    [Range(1, int.MaxValue)]
    public required int NoOfPersons { get; init; }

    [Required]
    public required DateTime FromDate { get; init; }

    [Required]
    public required DateTime ToDate { get; init; }

    [Required]
    [StringLength(512)]
    public required string Address { get; init; }

    [Range(1, long.MaxValue)]
    public required long ResortId { get; init; }
}
