namespace AppointMe.Architecture.Tests;

internal static class Rule
{
    public static void HasNoViolations(IEnumerable<string> violations, string rule)
    {
        var offenders = violations.Distinct().Order(StringComparer.Ordinal).ToArray();

        Assert.True(
            offenders.Length == 0,
            $"{rule}{Environment.NewLine}{string.Join(Environment.NewLine, offenders.Select(offender => "  - " + offender))}"
        );
    }
}
