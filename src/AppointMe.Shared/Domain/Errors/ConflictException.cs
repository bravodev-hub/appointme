namespace AppointMe.Shared.Domain.Errors;

public sealed class ConflictException(string message, ErrorCode? code = null) : DomainException(message, code);
