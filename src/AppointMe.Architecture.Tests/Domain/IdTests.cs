using System.Text.RegularExpressions;
using AppointMe.Shared.Domain;

namespace AppointMe.Architecture.Tests.Domain;

public partial class IdTests
{
    private static IEnumerable<Type> Ids =>
        Solution.Types.Where(type => !type.IsInterface && type.IsAssignableTo(typeof(IId)));

    private static string PrefixOf(Type id) => (string)id.GetProperty(nameof(IId.Prefix))!.GetValue(null)!;

    /// <summary>As in `AttendeeId.Prefix => CustomerId.Prefix`: an attendee has the id of its customer.</summary>
    private static bool TakesThePrefixOfAnother(Type id) =>
        Ids.Any(other => other != id && id.Calls(other, $"get_{nameof(IId.Prefix)}"));

    [GeneratedRegex("^[a-z]+$")]
    private static partial Regex LowerCaseLetters { get; }

    [Fact]
    public void should_find_ids()
    {
        Assert.NotEmpty(Ids);
    }

    [Fact]
    public void should_implement_IId()
    {
        var violations = Solution
            .Types.Where(type => type.IsValueType && type.HasNameEnding("Id") && !type.IsAssignableTo(typeof(IId)))
            .Where(type => type.GetProperty(nameof(IId.Value))?.PropertyType == typeof(Guid))
            .Select(type => type.FullName!);

        Rule.HasNoViolations(violations, "An id implements IId, so that it has a prefix in the API:");
    }

    [Fact]
    public void should_have_a_prefix_of_lower_case_letters()
    {
        var violations = Ids.Where(id => !LowerCaseLetters.IsMatch(PrefixOf(id)))
            .Select(id => $"{id.FullName} has '{PrefixOf(id)}'");

        Rule.HasNoViolations(violations, "The prefix of an id has only lower-case letters, such as `cus`:");
    }

    [Fact]
    public void should_have_a_prefix_of_their_own()
    {
        var violations = Ids.Where(id => !TakesThePrefixOfAnother(id))
            .GroupBy(PrefixOf)
            .Where(ids => ids.Count() > 1)
            .Select(ids => $"'{ids.Key}': {string.Join(", ", ids.Select(id => id.FullName))}");

        Rule.HasNoViolations(
            violations,
            "A prefix says what an id identifies, so no two have the same. Only an id with the value of another one takes its "
                + "prefix, `AttendeeId.Prefix => CustomerId.Prefix`:"
        );
    }
}
