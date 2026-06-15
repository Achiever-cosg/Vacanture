using System.ComponentModel.DataAnnotations;

namespace dotnetapp.Dtos;

/// <summary>
/// Request payload for the <c>POST /api/v1/users/register</c> endpoint.
/// Carries the credentials and profile fields needed to create a new user account.
/// The plaintext <see cref="Password"/> is never persisted; the service hashes it with BCrypt
/// before storing it on the <c>User</c> entity.
/// </summary>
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
