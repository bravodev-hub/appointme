using AppointMe.Shared.Domain.Errors;

namespace AppointMe.Api.ErrorHandling;

public static class ConcurrencyErrorCodes
{
    public static readonly ErrorCode ConcurrencyConflict = new("concurrency_conflict");
}
