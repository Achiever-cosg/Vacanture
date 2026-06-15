using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using dotnetapp.Dtos;
using dotnetapp.Services;

namespace dotnetapp.Controllers
{
    /// <summary>
    /// Versioned resource controller for <c>Review</c> aggregates.
    /// User-scoped <c>GET api/v1/users/{userId}/reviews</c> lives on <see cref="UsersController"/>.
    /// All exceptions (NotFoundException, ValidationException) propagate to
    /// <see cref="dotnetapp.Middleware.ExceptionHandlingMiddleware"/> for uniform RFC 7807 responses.
    /// </summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    public class ReviewsController : ControllerBase
    {
        private readonly ReviewService _reviewService;

        public ReviewsController(ReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        /// <summary>Returns all reviews.</summary>
        [HttpGet]
        [Authorize(Roles = "Admin,Customer")]
        [ProducesResponseType(typeof(IEnumerable<ReviewResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IEnumerable<ReviewResponse>>> GetAllReviewsAsync()
        {
            return Ok(await _reviewService.GetAllReviewsAsync());
        }

        /// <summary>Creates a new review for the specified user and returns the created resource.</summary>
        [HttpPost]
        [Authorize(Roles = "Customer")]
        [ProducesResponseType(typeof(ReviewResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ReviewResponse>> AddReviewAsync([FromBody] ReviewCreateRequest request)
        {
            // NotFoundException (missing user) propagates to ExceptionHandlingMiddleware → 404
            var created = await _reviewService.AddReviewAsync(request);
            return CreatedAtAction(nameof(GetAllReviewsAsync), created);
        }
    }
}
