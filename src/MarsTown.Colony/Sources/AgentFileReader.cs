using System.Globalization;
using System.Text.RegularExpressions;

namespace MarsTown.Colony.Sources;

/// <summary>Reads the agent definition files <c>.claude/agents/*.md</c> (research R4).</summary>
public static partial class AgentFileReader
{
    public const string AgentFolder = ".claude/agents";
    private const string FrontMatterFence = "---";
    private const string NameKey = "name:";
    private const string WorkplaceKey = "Workplace:";

    public static IReadOnlyList<AgentDefinition> ReadAll(string folder)
    {
        var dir = Path.Combine(folder, ".claude", "agents");
        if (!Directory.Exists(dir))
        {
            return [];
        }

        return
        [
            .. Directory.EnumerateFiles(dir, "*.md")
                .Order(StringComparer.Ordinal)
                .Select(file => Parse($"{AgentFolder}/{Path.GetFileName(file)}", File.ReadAllText(file))),
        ];
    }

    /// <summary>
    /// Parses one file's text. The name is the front matter's <c>name:</c>, first letter capitalized. The first line
    /// starting with <c>Workplace:</c> (any case, front matter or body) lists the workplace types, split on commas and
    /// the word "and", each lower-cased with spaces and underscores made hyphens; an empty list counts as no line.
    /// </summary>
    public static AgentDefinition Parse(string relativePath, string text)
    {
        var lines = text.Split('\n').Select(l => l.Trim()).ToList();
        return new AgentDefinition(relativePath, NameFrom(lines), WorkplaceFrom(lines));
    }

    /// <summary>A name as the colony shows it: first letter capitalized (<c>hodor</c> is <c>Hodor</c>).</summary>
    public static string Capitalize(string name) =>
        name.Length == 0 ? name : char.ToUpper(name[0], CultureInfo.InvariantCulture) + name[1..];

    private static string? NameFrom(List<string> lines)
    {
        if (lines.Count == 0 || lines[0] != FrontMatterFence)
        {
            return null;
        }

        foreach (var line in lines.Skip(1).TakeWhile(l => l != FrontMatterFence))
        {
            if (line.StartsWith(NameKey, StringComparison.Ordinal))
            {
                var name = line[NameKey.Length..].Trim();
                return name.Length == 0 ? null : Capitalize(name);
            }
        }

        return null;
    }

    private static IReadOnlyList<string>? WorkplaceFrom(List<string> lines)
    {
        var line = lines.FirstOrDefault(l => l.StartsWith(WorkplaceKey, StringComparison.OrdinalIgnoreCase));
        if (line is null)
        {
            return null;
        }

        var types = WorkplaceSeparator().Split(line[WorkplaceKey.Length..])
            .Select(Normalize)
            .Where(t => t.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        return types.Count == 0 ? null : types;
    }

    /// <summary>A place type as the registry names it: lower case, spaces and underscores made hyphens.</summary>
    private static string Normalize(string value) =>
        WhitespaceOrUnderscore().Replace(value.Trim().ToLowerInvariant(), "-");

    [GeneratedRegex(@",|\band\b", RegexOptions.IgnoreCase)]
    private static partial Regex WorkplaceSeparator();

    [GeneratedRegex(@"[\s_]+")]
    private static partial Regex WhitespaceOrUnderscore();
}
