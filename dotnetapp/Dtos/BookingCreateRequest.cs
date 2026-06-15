using System.ComponentModel.DataAnnotations;

namespace dotnetapp.Dtos;

/// <summary>
/// Request payload for the <c>POST /api/v1/bookings</c> endpoint.
/// Carries the fields a customer supplies when creating a new booking.
/// <para>
/// The <c>TotalPrice</c> is computed server-side from the resort's nightly price,
/// the number of nights between <see cref="FromDate"/> and <see cref="ToDate"/>, and
/// <see cref="NoOfPersons"/>; clients cannot influence it. The <c>Status</c> is also
/// server-managed: new bookings start as <c>"Confirmed"</c>, and transitions are
/// performed via <c>PUT /api/v1/bookings/{id}/status</c>. Both fields are intentionally
/// absent from this request shape.
/// </para>
/// </summary>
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
