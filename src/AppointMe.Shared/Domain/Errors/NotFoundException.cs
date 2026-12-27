namespace AppointMe.Shared.Domain.Errors;

public class NotFoundException(string message, ErrorCode? code = null) : DomainException(message, code);
