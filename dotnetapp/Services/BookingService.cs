using System.Collections.Generic;
using System.Data;
using Microsoft.EntityFrameworkCore;
using dotnetapp.Models;
using dotnetapp.Data;
using dotnetapp.Dtos;
using dotnetapp.Exceptions;
using dotnetapp.Mapping;
using Microsoft.Extensions.Logging;

namespace dotnetapp.Services
{
    public class BookingService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<BookingService> _logger;

        public BookingService(ApplicationDbContext context, ILogger<BookingService> logger)
        {
            _context = context;
            _logger  = logger;
        }

        public async Task<Booking> GetBookingByIdAsync(long id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Resort)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking is null)
                throw new NotFoundException($"Booking {id} not found.");

            return booking;
        }

        public async Task<IEnumerable<Booking>> GetBookingsByUserIdAsync(long userId)
        {
            return await _context.Bookings
                .Include(b => b.Resort)
                .Include(b => b.User)
                .Where(b => b.UserId == userId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Booking>> GetAllBookingsAsync()
        {
            return await _context.Bookings
                .Include(b => b.Resort)
                .Include(b => b.User)
                .ToListAsync();
        }

        [Obsolete("Use AddBookingAsync(BookingCreateRequest, long userId) instead.")]
        public async Task<Booking> AddBookingAsync(Booking booking)
        {
            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            var resort = await _context.Resorts.FindAsync(booking.ResortId);
            if (resort != null)
            {
                resort.Capacity -= booking.NoOfPersons;
                await _context.SaveChangesAsync();
            }

            return booking;
        }

        public async Task<Booking> AddBookingAsync(BookingCreateRequest req, long userId)
        {
            if (req.FromDate >= req.ToDate)
                throw new ValidationException(
                    "FromDate must be strictly before ToDate.", nameof(req.FromDate));

            if (req.NoOfPersons < 1)
                throw new ValidationException(
                    "NoOfPersons must be at least 1.", nameof(req.NoOfPersons));

            await using var tx = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var resort = await _context.Resorts.FindAsync(req.ResortId)
                         ?? throw new NotFoundException($"Resort {req.ResortId} not found.");

            if (req.NoOfPersons > resort.Capacity)
                throw new ValidationException(
                    $"NoOfPersons ({req.NoOfPersons}) exceeds resort capacity ({resort.Capacity}).",
                    nameof(req.NoOfPersons));

            bool overlap = await _context.Bookings.AnyAsync(b =>
                b.ResortId == req.ResortId &&
                b.Status   != "Cancelled"  &&
                b.FromDate < req.ToDate    &&
                req.FromDate < b.ToDate);

            if (overlap)
                throw new ConflictException(
                    "The requested dates overlap an existing booking for this resort.");

            int    nights     = (int)(req.ToDate.Date - req.FromDate.Date).TotalDays;
            double totalPrice = (double)(resort.Price ?? 0) * req.NoOfPersons * nights;

            var booking = req.ToEntity(userId);
            booking.TotalPrice = totalPrice;
            booking.Resort = resort;

            _context.Bookings.Add(booking);
            resort.Capacity -= req.NoOfPersons;

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            _logger.LogInformation(
                "Booking created for resort {ResortId} by user {UserId}: {Nights} nights, TotalPrice={TotalPrice}",
                req.ResortId, userId, nights, totalPrice);

            return booking;
        }

        public async Task DeleteBookingAsync(long id)
        {
            await using var tx = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var booking = await _context.Bookings.FindAsync(id)
                          ?? throw new NotFoundException($"Booking {id} not found.");

            bool wasActive = !string.Equals(
                booking.Status, "Cancelled", StringComparison.OrdinalIgnoreCase);

            if (wasActive)
            {
                var resort = await _context.Resorts.FindAsync(booking.ResortId)
                             ?? throw new NotFoundException(
                                 $"Resort {booking.ResortId} not found.");
                resort.Capacity += booking.NoOfPersons ?? 0;
            }

            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            _logger.LogInformation(
                "Booking {BookingId} deleted (capacity restored: {Restored}).",
                id, wasActive);
        }

        public async Task UpdateBookingStatusAsync(long id, string newStatus)
        {
            await using var tx = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var booking = await _context.Bookings.FindAsync(id)
                          ?? throw new NotFoundException($"Booking {id} not found.");

            string oldStatus = booking.Status ?? string.Empty;

            bool wasCancelled  = string.Equals(oldStatus,  "Cancelled", StringComparison.OrdinalIgnoreCase);
            bool goingCancelled = string.Equals(newStatus, "Cancelled", StringComparison.OrdinalIgnoreCase);

            var resort = await _context.Resorts.FindAsync(booking.ResortId)
                         ?? throw new NotFoundException(
                             $"Resort {booking.ResortId} not found.");

            if (goingCancelled && !wasCancelled)
            {
                // Active → Cancelled: restore capacity
                resort.Capacity += booking.NoOfPersons ?? 0;
            }
            else if (!goingCancelled && wasCancelled)
            {
                // Cancelled → Active (reactivation): verify capacity
                if ((resort.Capacity ?? 0) < (booking.NoOfPersons ?? 0))
                    throw new ConflictException(
                        $"Cannot reactivate booking: resort capacity ({resort.Capacity}) " +
                        $"is less than booking NoOfPersons ({booking.NoOfPersons}).");

                resort.Capacity -= booking.NoOfPersons ?? 0;
            }

            booking.Status = newStatus;

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            _logger.LogInformation(
                "Booking {BookingId} status changed from {OldStatus} to {NewStatus}.",
                id, oldStatus, newStatus);
        }
    }
}
