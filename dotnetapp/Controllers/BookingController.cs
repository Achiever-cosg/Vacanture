using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Asp.Versioning;
using dotnetapp.Dtos;
using dotnetapp.Mapping;
using dotnetapp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace dotnetapp.Controllers
{
    /// <summary>
    /// Canonical CRUD surface for booking resources.
    /// User-scoped bookings (GET /api/v1/users/{userId}/bookings) live on
    /// <c>UsersController</c>; this controller owns the booking resource itself.
    /// </summary>
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Produces("application/json")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public class BookingsController : ControllerBase
    {
        private readonly BookingService _bookingService;

        public BookingsController(BookingService bookingService)
        {
            _bookingService = bookingService;
        }

        /// <summary>Returns all bookings (admin view).</summary>
        [Authorize(Roles = "Admin,Customer")]
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<BookingResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllBookings()
        {
            var bookings = await _bookingService.GetAllBookingsAsync();
            return Ok(bookings.Select(b => b.ToResponse()));
        }

        /// <summary>Returns a single booking by its identifier.</summary>
        [Authorize(Roles = "Admin,Customer")]
        [HttpGet("{bookingId:long}")]
        [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetBookingById(long bookingId)
        {
            var booking = await _bookingService.GetBookingByIdAsync(bookingId);
            return Ok(booking.ToResponse());
        }

        /// <summary>
        /// Creates a new booking. The authenticated user's id is extracted from the JWT
        /// <c>NameIdentifier</c> claim; <c>TotalPrice</c> and <c>Status</c> are computed
        /// server-side and cannot be supplied by the client.
        /// </summary>
        [Authorize(Roles = "Customer")]
        [HttpPost]
        [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> CreateBooking([FromBody] BookingCreateRequest request)
        {
            long userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var booking = await _bookingService.AddBookingAsync(request, userId);
            var response = booking.ToResponse();

            return CreatedAtAction(
                nameof(GetBookingById),
                new { bookingId = response.BookingId },
                response);
        }

        /// <summary>
        /// Transitions an existing booking to a new lifecycle status (e.g. Cancelled).
        /// </summary>
        [Authorize(Roles = "Admin,Customer")]
        [HttpPut("{bookingId:long}/status")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> UpdateBookingStatus(
            long bookingId,
            [FromBody] BookingUpdateStatusRequest request)
        {
            await _bookingService.UpdateBookingStatusAsync(bookingId, request.Status);
            return NoContent();
        }

        /// <summary>Permanently removes a booking and restores resort capacity.</summary>
        [Authorize(Roles = "Admin,Customer")]
        [HttpDelete("{bookingId:long}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteBooking(long bookingId)
        {
            await _bookingService.DeleteBookingAsync(bookingId);
            return NoContent();
        }
    }
}
