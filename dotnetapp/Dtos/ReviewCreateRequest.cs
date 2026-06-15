using System.ComponentModel.DataAnnotations;

namespace dotnetapp.Dtos;

/// <summary>
/// Request payload for the <c>POST /api/v1/reviews</c> endpoint.
/// Carries the fields a user supplies when submitting a review.
/// </summary>
public sealed record ReviewCreateRequest
{
    [Required]
    [StringLength(256)]
    public required string Subject { get; init; }

    [Required]
    [StringLength(4000)]
    public required string Body { get; init; }

    [Required]
    [Range(1, 5)]
    public required int Rating { get; init; }

    [Required]
    public required long UserId { get; init; }
}
