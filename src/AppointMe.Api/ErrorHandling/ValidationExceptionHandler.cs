using AppointMe.Shared.Domain.Errors;
using Microsoft.AspNetCore.Diagnostics;

namespace AppointMe.Api.ErrorHandling;

internal sealed partial class ValidationExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ValidationExceptionHandler> logger
) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        if (exception is not ValidationException validationException)
        {
            return false;
        }

        LogValidationFailed(exception);

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
        var context = new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ApiProblem
            {
                Title = "Validation Error",
                Detail = validationException.UserMessage,
                Status = StatusCodes.Status400BadRequest,
                Code = validationException.Code,
            },
        };

        return await problemDetailsService.TryWriteAsync(context);
    }

    [LoggerMessage(LogLevel.Debug, "Unhandled validation exception occurred")]
    private partial void LogValidationFailed(Exception exception);
}
