using Microsoft.AspNetCore.Diagnostics;

namespace keymaster.Infrastructure.ErrorHandling;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var statusCode = exception switch
        {
            _ => StatusCodes.Status500InternalServerError
        };

        // Request.Path er allerede skrevet om til /Home/Error. Den oprindelige sti ligger i featuren.
        var path = httpContext.Features.Get<IExceptionHandlerPathFeature>()?.Path ?? httpContext.Request.Path.Value;

        logger.Log(statusCode >= StatusCodes.Status500InternalServerError ? LogLevel.Error : LogLevel.Warning,
            exception, "Unhandled exception while processing {Method} {Path}", httpContext.Request.Method, path);

        httpContext.Response.StatusCode = statusCode;

        // Websider får altid fejlsiden fra UseExceptionHandler.
        return ValueTask.FromResult(false);
    }
}
