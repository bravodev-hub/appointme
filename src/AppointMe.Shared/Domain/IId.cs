namespace AppointMe.Shared.Domain;

public interface IId
{
    static abstract string Prefix { get; }

    Guid Value { get; init; }

    static Guid NewId() => Guid.CreateVersion7();
}
