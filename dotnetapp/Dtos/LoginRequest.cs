using System.ComponentModel.DataAnnotations;

namespace dotnetapp.Dtos;

/// <summary>
/// Request payload for the <c>POST /api/v1/users/login</c> endpoint.
/// </summary>
public sealed record LoginRequest
{
    [Required]
    [EmailAddress]
    public required string Email { get; init; }

    [Required]
    public required string Password { get; init; }
}
