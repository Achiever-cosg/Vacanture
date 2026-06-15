using Microsoft.AspNetCore.Mvc;
using dotnetapp.Exceptions;

namespace dotnetapp.Middleware
{
    /// <summary>
    /// Middleware that catches unhandled exceptions and returns RFC 7807 ProblemDetails responses.
    /// </summary>
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;
        private readonly IWebHostEnvironment _env;

        public ExceptionHandlingMiddleware(
            RequestDelegate next,
            ILogger<ExceptionHandlingMiddleware> logger,
            IWebHostEnvironment env)
        {
            _next   = next;
            _logger = logger;
            _env    = env;
        }

        public async Task InvokeAsync(HttpContext ctx)
        {
            try
            {
                await _next(ctx);
            }
            catch (Exception ex)
            {
                var (status, title) = ex switch
                {
                    ValidationException         => (StatusCodes.Status422UnprocessableEntity, "Validation failed"),
                    ConflictException           => (StatusCodes.Status409Conflict,            "Conflict"),
                    ResortException             => (StatusCodes.Status409Conflict,            "Conflict"),
                    NotFoundException           => (StatusCodes.Status404NotFound,            "Resource not found"),
                    UnauthorizedAccessException => (StatusCodes.Status401Unauthorized,        "Unauthorized"),
                    _                           => (StatusCodes.Status500InternalServerError, "Unexpected error"),
                };

                _logger.LogError(ex, "Request {Method} {Path} failed: {Status}",
                    ctx.Request.Method, ctx.Request.Path, status);

                var problem = new ProblemDetails
                {
                    Status   = status,
                    Title    = title,
                    Detail   = status == StatusCodes.Status500InternalServerError
                                   ? "An unexpected error occurred."
                                   : ex.Message,
                    Instance = ctx.Request.Path,
                };

                if (_env.IsDevelopment())
                    problem.Extensions["stack"] = ex.ToString();

                ctx.Response.StatusCode  = status;
                ctx.Response.ContentType = "application/problem+json";
                await ctx.Response.WriteAsJsonAsync(problem);
            }
        }
    }
}
