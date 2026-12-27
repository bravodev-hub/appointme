using AppointMe.Shared.Domain.Errors;
using Microsoft.AspNetCore.Diagnostics;

namespace AppointMe.Api.ErrorHandling;

internal sealed partial class ConflictExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ConflictExceptionHandler> logger
) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        if (exception is not ConflictException conflictException)
        {
            return false;
        }

        LogConflict(exception);

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
        var context = new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ApiProblem
            {
                Title = "Conflict",
                Detail = conflictException.UserMessage,
                Status = StatusCodes.Status409Conflict,
                Code = conflictException.Code,
            },
        };

        return await problemDetailsService.TryWriteAsync(context);
    }

    [LoggerMessage(LogLevel.Debug, "Conflict occurred")]
    private partial void LogConflict(Exception exception);
}
