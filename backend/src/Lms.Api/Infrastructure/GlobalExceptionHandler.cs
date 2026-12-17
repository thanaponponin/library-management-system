using FluentValidation;
using Lms.Application.Common.Exceptions;
using Lms.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Lms.Api.Infrastructure;

/// <summary>
/// Single place that turns exceptions into RFC 9457 problem details. Expected (business) errors are
/// logged as warnings with their message; unexpected ones are logged as errors and their details
/// are never sent to the client.
/// </summary>
internal sealed class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title, code) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "One or more validation errors occurred.", "validation_failed"),
            AuthenticationFailedException => (StatusCodes.Status401Unauthorized, "Authentication failed.", "authentication_failed"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden.", "forbidden"),
            NotFoundException => (StatusCodes.Status404NotFound, "Resource not found.", "not_found"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict.", "conflict"),
            ConcurrencyException => (StatusCodes.Status409Conflict, "Concurrent update.", "concurrency_conflict"),
            DomainException d => (StatusCodes.Status409Conflict, "Business rule violation.", d.Code),
            OperationCanceledException when context.RequestAborted.IsCancellationRequested => (499, "Request cancelled.", "cancelled"),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.", "server_error"),
        };

        if (status >= 500)
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
        else
            logger.LogWarning("Request {Method} {Path} failed with {Status} ({Code}): {Message}",
                context.Request.Method, context.Request.Path, status, code, exception.Message);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = status >= 500 ? "Please try again later. If the problem persists, contact support." : exception.Message,
            Instance = context.Request.Path,
        };
        problem.Extensions["code"] = code;
        if (exception is ValidationException validation)
        {
            problem.Detail = "Please correct the highlighted fields.";
            problem.Extensions["errors"] = validation.Errors
                .GroupBy(e => ToCamelCase(e.PropertyName))
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
        }

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private static string ToCamelCase(string name) =>
        string.IsNullOrEmpty(name) ? name : char.ToLowerInvariant(name[0]) + name[1..];
}
