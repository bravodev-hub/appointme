using AppointMe.Shared.Domain.Errors;

namespace AppointMe.Api.ErrorHandling;

internal static class ErrorHandlingServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAppointMeErrorHandling()
        {
            return services
                .AddProblemDetails()
                .AddErrorCodes(ApiAssembly.Instance)
                .AddExceptionHandler<BadHttpRequestExceptionHandler>()
                .AddExceptionHandler<ValidationExceptionHandler>()
                .AddExceptionHandler<NotFoundExceptionHandler>()
                .AddExceptionHandler<ConflictExceptionHandler>()
                .AddExceptionHandler<AccessDeniedExceptionHandler>()
                .AddExceptionHandler<ConcurrencyExceptionHandler>()
                .AddExceptionHandler<GlobalExceptionHandler>();
        }
    }
}
