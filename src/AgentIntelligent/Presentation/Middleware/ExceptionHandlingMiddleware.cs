using AgentIntelligent.Domain.Exceptions;
using AgentIntelligent.Presentation.Endpoints;

namespace AgentIntelligent.Presentation.Middleware;

/// <summary>
/// Global exception handler: translates Domain and unexpected exceptions
/// into clean HTTP problem-detail responses.
/// Keeps error handling out of endpoint handlers (Single Responsibility).
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next   = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (DomainException ex)
        {
            _logger.LogWarning("Domain validation failed: {Message}", ex.Message);
            context.Response.StatusCode  = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new ErrorResponse("DomainError", ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception for {Method} {Path}",
                context.Request.Method, context.Request.Path);
            context.Response.StatusCode  = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(
                new ErrorResponse("InternalError", "An unexpected error occurred."));
        }
    }

    // ErrorResponse is defined in AgentEndpoints.cs (same Presentation layer)
}
