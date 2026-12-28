namespace AppointMe.Shared.Domain.Errors;

public sealed class NotFoundException(string name, Guid id) : DomainException($"No {name} with id '{id}' was found.")
{
    public override string UserMessage { get; } = $"This {name} no longer exists.";
}
