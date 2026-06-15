using System.ComponentModel.DataAnnotations;

namespace dotnetapp.Dtos;

/// <summary>
/// Request payload for the <c>PUT /api/v1/resorts/{id}</c> endpoint.
/// Mirrors <see cref="ResortCreateRequest"/> field-for-field; the resort id
/// travels in the route, never in the body, so a client cannot rebind a
/// payload onto a different aggregate.
/// </summary>
public sealed record ResortUpdateRequest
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
