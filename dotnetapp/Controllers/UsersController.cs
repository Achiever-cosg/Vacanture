using Asp.Versioning;
using dotnetapp.Dtos;
using dotnetapp.Mapping;
using dotnetapp.Services;
using Microsoft.AspNetCore.Mvc;

namespace dotnetapp.Controllers
{
    /// <summary>
    /// Versioned user endpoints: registration, login, profile lookup,
    /// and user-scoped booking/review collections.
    /// </summary>
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Produces("application/json")]
    public class UsersController : ControllerBase
    {
        private readonly UserService _userService;
        private readonly BookingService _bookingService;
        private readonly ReviewService _reviewService;

        public UsersController(
            UserService userService,
            BookingService bookingService,
            ReviewService reviewService)
        {
            _userService    = userService;
            _bookingService = bookingService;
            _reviewService  = reviewService;
        }

        // POST api/v1/users/register
        /// <summary>Registers a new user account.</summary>
        /// <response code="201">User created successfully.</response>
        /// <response code="400">Request body failed model validation.</response>
        /// <response code="409">Email address is already in use.</response>
        /// <response code="422">Semantic validation failed (e.g. password rules).</response>
        /// <response code="500">Unexpected server error.</response>
        [HttpPost("register")]
        [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Register([FromBody] UserRegisterRequest request)
        {
            var user     = await _userService.RegisterAsync(request);
            var response = user.ToResponse();

            return CreatedAtAction(
                nameof(GetUserById),
                new { userId = response.UserId },
                response);
        }

        // POST api/v1/users/login
        /// <summary>Authenticates a user and returns a JWT bearer token.</summary>
        /// <response code="200">Login successful; body contains the JWT.</response>
        /// <response code="400">Request body failed model validation.</response>
        /// <response code="401">Invalid credentials.</response>
        /// <response code="422">Semantic validation failed (e.g. account requires password reset).</response>
        /// <response code="500">Unexpected server error.</response>
        [HttpPost("login")]
        [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var response = await _userService.LoginAsync(request);
            return Ok(response);
        }

        // GET api/v1/users/{userId}
        /// <summary>Returns the profile for the specified user.</summary>
        /// <response code="200">User found; body contains the user profile.</response>
        /// <response code="400">Route parameter failed binding.</response>
        /// <response code="401">Authentication required.</response>
        /// <response code="403">Caller is not authorized to view this user.</response>
        /// <response code="404">User not found.</response>
        /// <response code="500">Unexpected server error.</response>
        [HttpGet("{userId:long}")]
        [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetUserById(long userId)
        {
            var user = await _userService.GetUserByIdAsync(userId);
            if (user is null)
                return NotFound();

            return Ok(user.ToResponse());
        }

        // GET api/v1/users/{userId}/bookings
        /// <summary>Returns all bookings belonging to the specified user.</summary>
        /// <response code="200">Collection returned (may be empty).</response>
        /// <response code="400">Route parameter failed binding.</response>
        /// <response code="401">Authentication required.</response>
        /// <response code="403">Caller is not authorized to view bookings for this user.</response>
        /// <response code="404">User not found.</response>
        /// <response code="500">Unexpected server error.</response>
        [HttpGet("{userId:long}/bookings")]
        [ProducesResponseType(typeof(IEnumerable<BookingResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetBookingsByUserId(long userId)
        {
            var bookings = await _bookingService.GetBookingsByUserIdAsync(userId);
            return Ok(bookings.Select(b => b.ToResponse()));
        }

        // GET api/v1/users/{userId}/reviews
        /// <summary>Returns all reviews submitted by the specified user.</summary>
        /// <response code="200">Collection returned (may be empty).</response>
        /// <response code="400">Route parameter failed binding.</response>
        /// <response code="401">Authentication required.</response>
        /// <response code="403">Caller is not authorized to view reviews for this user.</response>
        /// <response code="404">User not found.</response>
        /// <response code="500">Unexpected server error.</response>
        [HttpGet("{userId:long}/reviews")]
        [ProducesResponseType(typeof(IEnumerable<ReviewResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetReviewsByUserId(long userId)
        {
            var reviews = await _reviewService.GetReviewByUserIdAsync(userId);
            return Ok(reviews);
        }
    }
}
