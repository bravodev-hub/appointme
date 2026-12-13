using AppointMe.Shared.Domain;

namespace AppointMe.Architecture.Tests.Domain;

public class EventTests
{
    private static IEnumerable<Type> Events => Solution.Types
        .Where(type => type.IsClass && typeof(IDomainEvent).IsAssignableFrom(type));

    [Fact]
    public void should_find_events()
    {
        Assert.NotEmpty(Events);
    }

    [Fact]
    public void should_be_sealed()
    {
        var violations = Events
            .Where(type => !type.IsSealed)
            .Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "An event is a sealed record:");
    }

    [Fact]
    public void should_not_have_the_event_suffix()
    {
        var violations = Events
            .Where(type => type.HasNameEnding("Event"))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(violations,
            "An event is named for what happened, in the past tense, without an Event suffix:");
    }
}
