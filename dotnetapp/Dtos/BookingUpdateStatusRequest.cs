using System.ComponentModel.DataAnnotations;

namespace dotnetapp.Dtos;

/// <summary>
/// Request payload for the <c>PUT /api/v1/bookings/{bookingId}/status</c> endpoint.
/// Carries only the new lifecycle status for an existing booking.
/// </summary>
public sealed record BookingUpdateStatusRequest
{
    [Required]
    [StringLength(32)]
    public required string Status { get; init; }
}
