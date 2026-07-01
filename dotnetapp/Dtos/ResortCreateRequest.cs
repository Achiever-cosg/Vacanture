using System.ComponentModel.DataAnnotations;

namespace dotnetapp.Dtos;

public sealed record ResortCreateRequest
{
    [Required]
    [StringLength(256)]
    public required string ResortName { get; init; }

    [Required]
    [Url]
    [StringLength(2048)]
    public required string ResortImageUrl { get; init; }

    [Required]
    [StringLength(256)]
    public required string ResortLocation { get; init; }

    [Required]
    [StringLength(64)]
    public required string ResortAvailableStatus { get; init; }

    [Range(0, long.MaxValue)]
    public required long Price { get; init; }

    [Range(0, int.MaxValue)]
    public required int Capacity { get; init; }

    [StringLength(2000)]
    public string? Description { get; init; }
}
