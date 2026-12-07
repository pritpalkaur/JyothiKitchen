using FoodOrdering.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.Api.Middleware;

/// <summary>
/// Converts unhandled exceptions into RFC 7807 problem responses.
/// Internal details are logged, never returned to the client.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Request was cancelled by the client");
            context.Response.StatusCode = 499; // client closed request; nobody is listening for a body
            return true;
        }

        var (status, title, code, detail) = exception switch
        {
            DomainException ex => (StatusCodes.Status422UnprocessableEntity, "Business rule violated", "business_rule", ex.Message),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Conflict", "concurrency_conflict",
                "This record was changed by someone else. Reload and try again."),
            BadHttpRequestException ex => (ex.StatusCode, "Bad request", "bad_request", (string?)null),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred", "server_error",
                "Something went wrong on our side. Please try again; if it keeps happening, contact us with the correlation id."),
        };

        if (status >= 500)
            logger.LogError(exception, "Unhandled exception processing {Method} {Path}", context.Request.Method, context.Request.Path);
        else
            logger.LogWarning("Request failed with {StatusCode} ({ErrorCode}): {Message}", status, code, exception.Message);

        context.Response.StatusCode = status;
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        problem.Extensions["code"] = code;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception,
        });
    }
}
