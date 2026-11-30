using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tazkarti.API.Common.Exceptions;

namespace Tazkarti.API.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IProblemDetailsService problemDetailsService)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            int statusCode = GetStatusCode(ex);
            string message = ex.Message;

            if (statusCode == StatusCodes.Status500InternalServerError)
            {
                _logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
                message = "An unexpected error occurred.";
            }
            else
            {
                _logger.LogWarning("{Status} on {Method} {Path}: {Message}", statusCode, context.Request.Method, context.Request.Path, ex.Message);
            }

            if (ex is DbUpdateConcurrencyException)
            {
                message = "The data was changed by another request. Please refresh and try again.";
            }

            context.Response.StatusCode = statusCode;

            var problem = new ProblemDetails
            {
                Status = statusCode,
                Detail = message,
                Instance = context.Request.Path
            };

            await problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = problem
            });
        }
    }

    private static int GetStatusCode(Exception ex)
    {
        if (ex is ValidationException) return StatusCodes.Status400BadRequest;
        if (ex is UnauthorizedException) return StatusCodes.Status401Unauthorized;
        if (ex is ForbiddenException) return StatusCodes.Status403Forbidden;
        if (ex is NotFoundException) return StatusCodes.Status404NotFound;
        if (ex is ConflictException) return StatusCodes.Status409Conflict;
        if (ex is DbUpdateConcurrencyException) return StatusCodes.Status409Conflict;

        return StatusCodes.Status500InternalServerError;
    }
}
