// ============================================================================
// GlobalExceptionHandler.cs
// ONE place that catches ANY unhandled exception from ANY controller/service/repository
// and turns it into the standard ApiResponseDto JSON with HTTP 500.
// WHY: Without this, every action would need its own try/catch (like the old
//      DatabaseTestController had). With it, controllers stay short and CRUD actions
//      you add later get consistent error handling for free.
// Registered in Program.cs: AddExceptionHandler<GlobalExceptionHandler>() + app.UseExceptionHandler().
// ============================================================================

// WHAT: Imports ApiResponseDto.
using backend.Dtos;
// WHAT: Imports IExceptionHandler (built into ASP.NET Core 8+).
using Microsoft.AspNetCore.Diagnostics;

// WHAT: Namespace for request-pipeline components.
namespace backend.Middleware;

// WHAT: Implements IExceptionHandler. `sealed` - not meant to be inherited.
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    // WHAT: Logger - writes the FULL exception (stack trace) to the server logs.
    // WHY : Details belong in logs, not in the HTTP response (security).
    private readonly ILogger<GlobalExceptionHandler> _logger;

    // WHAT: Tells us whether we are in Development (to show more detail locally).
    private readonly IHostEnvironment _environment;

    // WHAT: Constructor injection of logger + environment (both registered by the framework).
    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    // WHAT: Called by the exception-handler middleware whenever an exception escapes.
    // NOTE: The CancellationToken parameter here is REQUIRED by the IExceptionHandler interface
    //       (framework contract) - unlike our own methods, we cannot leave it out.
    //       Return true = "handled, stop"; false = let the next handler try.
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // WHAT: Log the error with the request path. {Path} is a STRUCTURED logging placeholder
        //       (stored as a searchable field, not just concatenated text).
        _logger.LogError(exception, "Unhandled exception for {Method} {Path}",
            httpContext.Request.Method, httpContext.Request.Path);

        // WHAT: Message for the client. Generic in production (never leak SQL/server details),
        //       the real exception message in Development to speed up debugging.
        var message = _environment.IsDevelopment()
            ? exception.Message
            : "An unexpected error occurred. Please try again later.";

        // WHAT: HTTP 500 Internal Server Error.
        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        // WHAT: Write the error in the standard ApiResponseDto format (traceId goes in Data).
        // WHY : TraceIdentifier lets you match a user's error report to the exact log entry.
        await httpContext.Response.WriteAsJsonAsync(
            ApiResponseDto<object>.Fail(message, new { traceId = httpContext.TraceIdentifier }),
            cancellationToken);

        // WHAT: We handled it.
        return true;
    }
    // IMPROVE: map specific exceptions to specific codes later, e.g.
    //          KeyNotFoundException -> 404, UnauthorizedAccessException -> 403,
    //          SqlException number 2627 (duplicate key) -> 409 Conflict.
}
