using System.ComponentModel.DataAnnotations;

namespace dotnetapp.Dtos;

public sealed record UserRegisterRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public required string Email { get; init; }

    [Required]
    [StringLength(128, MinimumLength = 8)]
    public required string Password { get; init; }

    [Required]
    [StringLength(128)]
    public required string UserName { get; init; }

    [Required]
    [StringLength(32)]
    public required string MobileNumber { get; init; }

    [Required]
    [StringLength(32)]
    public required string UserRole { get; init; }
}
