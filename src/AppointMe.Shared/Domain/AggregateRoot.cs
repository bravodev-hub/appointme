using System.ComponentModel.DataAnnotations.Schema;

namespace AppointMe.Shared.Domain;

public abstract record AggregateRoot
{
    public void Raise(IDomainEvent @event)
    {
        Events.Add(@event);
    }

    // Not persisted: Wolverine publishes these when the unit of work is saved.
    [NotMapped]
    public List<IDomainEvent> Events { get; } = [];
}
