using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using dotnetapp.Dtos;
using dotnetapp.Services;

namespace dotnetapp.Controllers
{
    /// <summary>
    /// Versioned resource controller for <c>Resort</c> aggregates.
    /// All exceptions (NotFoundException, ConflictException, ValidationException) propagate
    /// to <see cref="dotnetapp.Middleware.ExceptionHandlingMiddleware"/> for uniform RFC 7807 responses.
    /// </summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    public class ResortsController : ControllerBase
    {
        private readonly ResortService _resortService;

        public ResortsController(ResortService resortService)
        {
            _resortService = resortService;
        }

        /// <summary>Returns all resorts.</summary>
        [HttpGet]
        [Authorize(Roles = "Admin,Customer")]
        [ProducesResponseType(typeof(IEnumerable<ResortResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IEnumerable<ResortResponse>>> GetAllResortsAsync()
        {
            return Ok(await _resortService.GetAllResortsAsync());
        }

        /// <summary>Returns a single resort by its identifier.</summary>
        /// <param name="id">Resort primary key.</param>
        [HttpGet("{id:long}")]
        [Authorize(Roles = "Admin,Customer")]
        [ProducesResponseType(typeof(ResortResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ResortResponse>> GetResortByIdAsync(long id)
        {
            // NotFoundException propagates to ExceptionHandlingMiddleware → 404
            var resort = await _resortService.GetResortByIdAsync(id);
            return Ok(resort);
        }

        /// <summary>Creates a new resort and returns the created resource.</summary>
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(ResortResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ResortResponse>> AddResortAsync([FromBody] ResortCreateRequest request)
        {
            // ConflictException propagates to ExceptionHandlingMiddleware → 409
            var created = await _resortService.AddResortAsync(request);
            return CreatedAtAction(nameof(GetResortByIdAsync), new { id = created.ResortId }, created);
        }

        /// <summary>Updates an existing resort.</summary>
        /// <param name="id">Resort primary key.</param>
        [HttpPut("{id:long}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateResortAsync(long id, [FromBody] ResortUpdateRequest request)
        {
            // NotFoundException / ConflictException propagate to ExceptionHandlingMiddleware
            await _resortService.UpdateResortAsync(id, request);
            return NoContent();
        }

        /// <summary>Deletes a resort and its dependent bookings.</summary>
        /// <param name="id">Resort primary key.</param>
        [HttpDelete("{id:long}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteResortAsync(long id)
        {
            // NotFoundException propagates to ExceptionHandlingMiddleware → 404
            await _resortService.DeleteResortAsync(id);
            return NoContent();
        }
    }
}
