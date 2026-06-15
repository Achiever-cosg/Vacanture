using dotnetapp.Dtos;
using dotnetapp.Models;

namespace dotnetapp.Mapping;

/// <summary>
/// Static extension methods for manual mapping between domain entities and DTOs.
/// No third-party mapper libraries are used; all projections are explicit.
/// </summary>
public static class Mappers
{
    // -------------------------------------------------------------------------
    // User
    // -------------------------------------------------------------------------

    /// <summary>
    /// Projects a <see cref="User"/> entity to a <see cref="UserResponse"/> DTO.
    /// The <c>Password</c> field is intentionally excluded.
    /// </summary>
    public static UserResponse ToResponse(this User user) => new()
    {
        UserId         = user.UserId ?? 0,
        Email          = user.Email          ?? string.Empty,
        UserName       = user.UserName       ?? string.Empty,
        MobileNumber   = user.MobileNumber   ?? string.Empty,
        UserRole       = user.UserRole       ?? string.Empty,
    };

    /// <summary>
    /// Maps a <see cref="UserRegisterRequest"/> to a new <see cref="User"/> entity.
    /// The password is stored as-is; the service layer is responsible for hashing.
    /// </summary>
    public static User ToEntity(this UserRegisterRequest req) => new()
    {
        Email        = req.Email,
        Password     = req.Password,
        UserName     = req.UserName,
        MobileNumber = req.MobileNumber,
        UserRole     = req.UserRole,
    };

    // -------------------------------------------------------------------------
    // Resort
    // -------------------------------------------------------------------------

    /// <summary>
    /// Projects a <see cref="Resort"/> entity to a <see cref="ResortResponse"/> DTO.
    /// The <c>Bookings</c> navigation collection is intentionally excluded.
    /// </summary>
    public static ResortResponse ToResponse(this Resort resort) => new()
    {
        ResortId              = resort.ResortId              ?? 0,
        ResortName            = resort.ResortName            ?? string.Empty,
        ResortImageUrl        = resort.ResortImageUrl        ?? string.Empty,
        ResortLocation        = resort.ResortLocation        ?? string.Empty,
        ResortAvailableStatus = resort.ResortAvailableStatus ?? string.Empty,
        Price                 = resort.Price                 ?? 0,
        Capacity              = resort.Capacity              ?? 0,
        Description           = resort.Description,
    };

    /// <summary>
    /// Maps a <see cref="ResortCreateRequest"/> to a new <see cref="Resort"/> entity.
    /// </summary>
    public static Resort ToEntity(this ResortCreateRequest req) => new()
    {
        ResortName            = req.ResortName,
        ResortImageUrl        = req.ResortImageUrl,
        ResortLocation        = req.ResortLocation,
        ResortAvailableStatus = req.ResortAvailableStatus,
        Price                 = req.Price,
        Capacity              = req.Capacity,
        Description           = req.Description,
    };

    /// <summary>
    /// Applies all fields from a <see cref="ResortUpdateRequest"/> onto an existing
    /// <see cref="Resort"/> entity in place (mutates the passed resort).
    /// </summary>
    public static void ApplyTo(this ResortUpdateRequest req, Resort resort)
    {
        resort.ResortName            = req.ResortName;
        resort.ResortImageUrl        = req.ResortImageUrl;
        resort.ResortLocation        = req.ResortLocation;
        resort.ResortAvailableStatus = req.ResortAvailableStatus;
        resort.Price                 = req.Price;
        resort.Capacity              = req.Capacity;
        resort.Description           = req.Description;
    }

    // -------------------------------------------------------------------------
    // Booking
    // -------------------------------------------------------------------------

    /// <summary>
    /// Projects a <see cref="Booking"/> entity to a <see cref="BookingResponse"/> DTO.
    /// <c>ResortName</c> is denormalized from the <c>Resort</c> navigation property.
    /// </summary>
    public static BookingResponse ToResponse(this Booking booking) => new()
    {
        BookingId   = booking.BookingId   ?? 0,
        NoOfPersons = booking.NoOfPersons ?? 0,
        FromDate    = booking.FromDate    ?? default,
        ToDate      = booking.ToDate      ?? default,
        Status      = booking.Status      ?? string.Empty,
        TotalPrice  = booking.TotalPrice  ?? 0,
        Address     = booking.Address     ?? string.Empty,
        UserId      = booking.UserId      ?? 0,
        ResortId    = booking.ResortId    ?? 0,
        ResortName  = booking.Resort?.ResortName ?? string.Empty,
    };

    /// <summary>
    /// Maps a <see cref="BookingCreateRequest"/> to a new <see cref="Booking"/> entity.
    /// Sets <c>UserId</c> from the supplied parameter and <c>Status</c> to <c>"Confirmed"</c>.
    /// <c>TotalPrice</c> is intentionally left unset; the service layer computes it.
    /// </summary>
    public static Booking ToEntity(this BookingCreateRequest req, long userId) => new()
    {
        NoOfPersons = req.NoOfPersons,
        FromDate    = req.FromDate,
        ToDate      = req.ToDate,
        Address     = req.Address,
        ResortId    = req.ResortId,
        UserId      = userId,
        Status      = "Confirmed",
    };

    // -------------------------------------------------------------------------
    // Review
    // -------------------------------------------------------------------------

    /// <summary>
    /// Projects a <see cref="Review"/> entity to a <see cref="ReviewResponse"/> DTO.
    /// <c>UserName</c> is denormalized from the <c>User</c> navigation property.
    /// </summary>
    public static ReviewResponse ToResponse(this Review review) => new()
    {
        ReviewId    = review.ReviewId    ?? 0,
        Subject     = review.Subject     ?? string.Empty,
        Body        = review.Body        ?? string.Empty,
        Rating      = review.Rating      ?? 0,
        DateCreated = review.DateCreated ?? default,
        UserId      = review.UserId      ?? 0,
        UserName    = review.User?.UserName ?? string.Empty,
    };

    /// <summary>
    /// Maps a <see cref="ReviewCreateRequest"/> to a new <see cref="Review"/> entity.
    /// Sets <c>DateCreated</c> to <see cref="DateTime.UtcNow"/>.
    /// </summary>
    public static Review ToEntity(this ReviewCreateRequest req) => new()
    {
        Subject     = req.Subject,
        Body        = req.Body,
        Rating      = req.Rating,
        UserId      = req.UserId,
        DateCreated = DateTime.UtcNow,
    };
}
