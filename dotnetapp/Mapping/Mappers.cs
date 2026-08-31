using dotnetapp.Dtos;
using dotnetapp.Models;

namespace dotnetapp.Mapping;

public static class Mappers
{
    public static UserResponse ToResponse(this User user) => new()
    {
        UserId         = user.UserId ?? 0,
        Email          = user.Email          ?? string.Empty,
        UserName       = user.UserName       ?? string.Empty,
        MobileNumber   = user.MobileNumber   ?? string.Empty,
        UserRole       = user.UserRole,
    };

    public static User ToEntity(this UserRegisterRequest req) => new()
    {
        Email        = req.Email,
        Password     = req.Password,
        UserName     = req.UserName,
        MobileNumber = req.MobileNumber,
        UserRole     = req.UserRole,
    };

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

    public static BookingResponse ToResponse(this Booking booking) => new()
    {
        BookingId      = booking.BookingId   ?? 0,
        NoOfPersons    = booking.NoOfPersons ?? 0,
        FromDate       = booking.FromDate    ?? default,
        ToDate         = booking.ToDate      ?? default,
        Status         = booking.Status      ?? string.Empty,
        TotalPrice     = booking.TotalPrice  ?? 0,
        Address        = booking.Address     ?? string.Empty,
        UserId         = booking.UserId      ?? 0,
        ResortId       = booking.ResortId    ?? 0,
        ResortName     = booking.Resort?.ResortName ?? string.Empty,
        ResortLocation = booking.Resort?.ResortLocation ?? string.Empty,
    };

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

    public static Review ToEntity(this ReviewCreateRequest req) => new()
    {
        Subject     = req.Subject,
        Body        = req.Body,
        Rating      = req.Rating,
        UserId      = req.UserId,
        DateCreated = DateTime.UtcNow,
    };
}
