using System.ComponentModel.DataAnnotations;

namespace dotnetapp.Dtos;

public sealed record BookingUpdateStatusRequest
{
    [Required]
    [StringLength(32)]
    public required string Status { get; init; }
}
