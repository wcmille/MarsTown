namespace MarsTown.Presence;

/// <summary>The <c>Workplace:</c> line of an agent definition file (contracts/workplace-line.md).</summary>
public static class WorkplaceLine
{
    public const string Prefix = "Workplace:";

    private static readonly char[] Separators = [' ', '\t', '_', '-'];

    /// <summary>
    /// The normalized workplace types of the first <c>Workplace:</c> line, in order, without empty entries or
    /// repeats; empty when there is no such line. Unknown names are kept for the reader to warn about.
    /// </summary>
    public static IReadOnlyList<string> Parse(string definitionText)
    {
        foreach (var raw in definitionText.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith(Prefix, StringComparison.Ordinal))
            {
                return
                [
                    .. line[Prefix.Length..]
                        .Split(',')
                        .Select(Normalize)
                        .Where(type => type.Length > 0)
                        .Distinct(StringComparer.Ordinal),
                ];
            }
        }

        return [];
    }

    /// <summary>A place type name as readers compare it: lowercase, words joined by single hyphens.</summary>
    public static string Normalize(string placeType) =>
        string.Join('-', placeType.ToLowerInvariant().Split(Separators, StringSplitOptions.RemoveEmptyEntries));
}
