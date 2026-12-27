namespace AppointMe.Shared.Domain.Errors;

public class ConflictException(string message, ErrorCode? code = null) : DomainException(message, code);
