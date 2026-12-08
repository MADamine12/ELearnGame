using LearnRealm.Infrastructure.Identity;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace LearnRealm.Api.Infrastructure;

public sealed class LearnRealmExceptionHandler(
    ILogger<LearnRealmExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            ArgumentException => (StatusCodes.Status400BadRequest, "The request is invalid."),
            IdentityOperationException => (StatusCodes.Status400BadRequest, "Account operation failed."),
            UnauthorizedAccessException => (StatusCodes.Status403Forbidden, "Access is forbidden."),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
        };

        logger.LogError(exception, "Request failed with status code {StatusCode}.", statusCode);
        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/problem+json";
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = statusCode < StatusCodes.Status500InternalServerError ? exception.Message : null
        };
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
