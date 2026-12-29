using AppointMe.Shared.Identifiers;

namespace AppointMe.Aspire;

internal static class IdConverter
{
    /// <summary>
    /// Converts what follows the prefix: <c>cus_01h455vb4pex5vsknk084sn02q</c> to its GUID, and <c>cus_</c> with a GUID to
    /// the id.
    /// </summary>
    public static Task<ExecuteCommandResult> Convert(ExecuteCommandContext context)
    {
        var text = context.Arguments.GetString("id")!.Trim();
        var start = text.LastIndexOf('_') + 1;
        var (prefix, value) = (text[..start], text[start..]);

        var result = value switch
        {
            _ when Base32.TryDecode(value, out var guid) => Converted(guid.ToString()),
            _ when Guid.TryParse(value, out var guid) => Converted(prefix + Base32.Encode(guid)),
            _ => CommandResults.Failure($"'{text}' is neither an id nor a GUID."),
        };

        return Task.FromResult(result);
    }

    private static ExecuteCommandResult Converted(string text) =>
        CommandResults.Success("Converted.", text, CommandResultFormat.Text, displayImmediately: true);
}
