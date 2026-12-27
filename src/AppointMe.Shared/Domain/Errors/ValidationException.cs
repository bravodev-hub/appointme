namespace AppointMe.Shared.Domain.Errors;

public class ValidationException(string message, ErrorCode? code = null) : DomainException(message, code);
