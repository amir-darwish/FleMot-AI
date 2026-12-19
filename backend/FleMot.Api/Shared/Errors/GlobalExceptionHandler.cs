using System.Diagnostics;

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace FleMot.Api.Shared.Errors;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Same value ASP.NET Core uses by default, set here so the log line and the response always match.
        string traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        int status = exception switch
        {
            UnsupportedLanguageException or SameLanguageException or InvalidWordException => StatusCodes.Status400BadRequest,
            UserNotRegisteredException => StatusCodes.Status403Forbidden,
            ServiceUnavailableException => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError,
        };

        string code = exception is DomainException domainException ? domainException.Code : "internal_error";

        if (status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception. TraceId: {TraceId}", traceId);
        }
        else
        {
            // No stack trace: these errors are expected, our code has no bug.
            logger.LogWarning("Domain error {Code}. TraceId: {TraceId}", code, traceId);
        }

        httpContext.Response.StatusCode = status;

        // No exception text here: it can contain library details, SQL or connection info (ADR 0003).
        ProblemDetails problemDetails = new ProblemDetails
        {
            Status = status,
            Title = ReasonPhrases.GetReasonPhrase(status),
            Extensions =
            {
                ["code"] = code,
                ["traceId"] = traceId,
            },
        };

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception,
        });
    }
}
