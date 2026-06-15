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
    /// <summary>
    /// Owns booking domain rules: date validation, capacity management, overlap detection,
    /// server-side TotalPrice computation, and transactional integrity.
    /// </summary>
    public class BookingService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<BookingService> _logger;

        public BookingService(ApplicationDbContext context, ILogger<BookingService> logger)
        {
            _context = context;
            _logger  = logger;
        }

        /// <summary>
        /// Retrieves a single booking by its primary key.
        /// Throws <see cref="NotFoundException"/> when no booking with <paramref name="id"/> exists.
        /// </summary>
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

        /// <summary>Retrieves all bookings for the given user.</summary>
        public async Task<IEnumerable<Booking>> GetBookingsByUserIdAsync(long userId)
        {
            return await _context.Bookings
                .Include(b => b.Resort)
                .Include(b => b.User)
                .Where(b => b.UserId == userId)
                .ToListAsync();
        }

        /// <summary>Retrieves all bookings (admin view).</summary>
        public async Task<IEnumerable<Booking>> GetAllBookingsAsync()
        {
            return await _context.Bookings
                .Include(b => b.Resort)
                .Include(b => b.User)
                .ToListAsync();
        }

        /// <summary>
        /// Legacy overload kept for backward compatibility until <c>BookingController</c>
        /// is replaced in task 15.3.  Persists the booking entity directly (no validation,
        /// no capacity management) — the refactored overload
        /// <see cref="AddBookingAsync(BookingCreateRequest, long)"/> should be used instead.
        /// </summary>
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

        /// <summary>
        /// Creates a new booking, enforcing date-order, capacity, and overlap rules.
        /// Decrements <c>Resort.Capacity</c> within the same serializable transaction.
        /// </summary>
        /// <param name="req">Validated request DTO (TotalPrice is ignored).</param>
        /// <param name="userId">Id of the authenticated user making the request.</param>
        /// <returns>The persisted <see cref="Booking"/> entity.</returns>
        /// <exception cref="ValidationException">Date order or capacity rule violated.</exception>
        /// <exception cref="ConflictException">Date range overlaps an existing booking.</exception>
        /// <exception cref="NotFoundException">The target resort does not exist.</exception>
        public async Task<Booking> AddBookingAsync(BookingCreateRequest req, long userId)
        {
            // ── Pre-transaction validation (no DB round-trip needed) ──────────────────
            if (req.FromDate >= req.ToDate)
                throw new ValidationException(
                    "FromDate must be strictly before ToDate.", nameof(req.FromDate));

            if (req.NoOfPersons < 1)
                throw new ValidationException(
                    "NoOfPersons must be at least 1.", nameof(req.NoOfPersons));

            // ── Serializable transaction covers the read-then-write sequence ─────────
            await using var tx = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var resort = await _context.Resorts.FindAsync(req.ResortId)
                         ?? throw new NotFoundException($"Resort {req.ResortId} not found.");

            if (req.NoOfPersons > resort.Capacity)
                throw new ValidationException(
                    $"NoOfPersons ({req.NoOfPersons}) exceeds resort capacity ({resort.Capacity}).",
                    nameof(req.NoOfPersons));

            // Overlap: [FromDate, ToDate) ∩ [b.FromDate, b.ToDate) ≠ ∅
            bool overlap = await _context.Bookings.AnyAsync(b =>
                b.ResortId == req.ResortId &&
                b.Status   != "Cancelled"  &&
                b.FromDate < req.ToDate    &&
                req.FromDate < b.ToDate);

            if (overlap)
                throw new ConflictException(
                    "The requested dates overlap an existing booking for this resort.");

            // ── Compute TotalPrice server-side; ignore any client-supplied value ─────
            int    nights     = (int)(req.ToDate.Date - req.FromDate.Date).TotalDays;
            double totalPrice = (double)(resort.Price ?? 0) * req.NoOfPersons * nights;

            // ── Persist booking and decrement capacity in one transaction ─────────────
            var booking = req.ToEntity(userId);
            booking.TotalPrice = totalPrice;

            _context.Bookings.Add(booking);
            resort.Capacity -= req.NoOfPersons;

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            _logger.LogInformation(
                "Booking created for resort {ResortId} by user {UserId}: {Nights} nights, TotalPrice={TotalPrice}",
                req.ResortId, userId, nights, totalPrice);

            return booking;
        }

        /// <summary>
        /// Deletes the booking.  If the booking was not already <c>Cancelled</c>,
        /// restores <c>Resort.Capacity</c> within the same serializable transaction.
        /// </summary>
        /// <exception cref="NotFoundException">Booking or resort not found.</exception>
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

        /// <summary>
        /// Transitions the booking to <paramref name="newStatus"/>.
        /// <list type="bullet">
        ///   <item>Any status → <c>Cancelled</c>: capacity is restored.</item>
        ///   <item><c>Cancelled</c> → active: throws <see cref="ConflictException"/> if
        ///   current capacity is insufficient.</item>
        /// </list>
        /// </summary>
        /// <exception cref="NotFoundException">Booking or resort not found.</exception>
        /// <exception cref="ConflictException">
        /// Reactivation rejected because resort capacity is insufficient.
        /// </exception>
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
            // Active → Active (e.g. Confirmed → Pending): no capacity change needed

            booking.Status = newStatus;

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            _logger.LogInformation(
                "Booking {BookingId} status changed from {OldStatus} to {NewStatus}.",
                id, oldStatus, newStatus);
        }
    }
}
