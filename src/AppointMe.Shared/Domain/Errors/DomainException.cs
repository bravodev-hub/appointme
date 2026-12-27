namespace AppointMe.Shared.Domain.Errors;

public abstract class DomainException(string message, ErrorCode? code = null) : Exception(message)
{
    public ErrorCode? Code { get; } = code;
}
