namespace AppointMe.Shared.Domain.Errors;

public sealed class ValidationException(string message, ErrorCode? code = null) : DomainException(message, code);
