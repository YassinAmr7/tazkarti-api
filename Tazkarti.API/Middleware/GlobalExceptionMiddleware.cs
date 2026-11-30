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
                throw;

            var (status, detail) = MapException(ex);

            if (status == StatusCodes.Status500InternalServerError)
                _logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
            else
                _logger.LogWarning("{Status} on {Method} {Path}: {Message}", status, context.Request.Method, context.Request.Path, ex.Message);

            context.Response.StatusCode = status;
            await problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                Exception = ex,
                ProblemDetails = new ProblemDetails
                {
                    Status = status,
                    Detail = detail,
                    Instance = context.Request.Path
                }
            });
        }
    }

    private static (int Status, string Detail) MapException(Exception ex) => ex switch
    {
        ValidationException => (StatusCodes.Status400BadRequest, ex.Message),
        UnauthorizedException => (StatusCodes.Status401Unauthorized, ex.Message),
        ForbiddenException => (StatusCodes.Status403Forbidden, ex.Message),
        NotFoundException => (StatusCodes.Status404NotFound, ex.Message),
        ConflictException => (StatusCodes.Status409Conflict, ex.Message),
        DbUpdateConcurrencyException => (StatusCodes.Status409Conflict,
            "The data was changed by another request. Please refresh and try again."),
        _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
    };
}
