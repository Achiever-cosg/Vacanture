using System.ComponentModel.DataAnnotations;

namespace dotnetapp.Dtos;

/// <summary>
/// Request payload for the <c>POST /api/v1/resorts</c> endpoint.
/// Carries the fields needed to create a new resort. Length, range, and URL
/// constraints here form the syntactic-validation layer; rules that depend on
/// other rows (such as duplicate <c>ResortName</c>) are enforced in the service
/// layer and surface as <c>ConflictException</c>.
/// </summary>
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
