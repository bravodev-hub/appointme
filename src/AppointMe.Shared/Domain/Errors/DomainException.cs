namespace AppointMe.Shared.Domain.Errors;

public abstract class DomainException(string message, ErrorCode? code = null) : Exception(message)
{
    public ErrorCode? Code { get; } = code;

    /// <summary>
    /// The message for the user. <see cref="Exception.Message"/> goes to the log and can say more, such as an id.
    /// </summary>
    public virtual string UserMessage => Message;
}
