using System.Globalization;
using System.Text.RegularExpressions;
using MarsTown.Colony.Registry;

namespace MarsTown.Colony.Sources;

/// <summary>Reads the agent definition files <c>.claude/agents/*.md</c> (research R4).</summary>
public static partial class AgentFileReader
{
    public const string AgentFolder = ".claude/agents";
    private const string FrontMatterFence = "---";
    private const string NameKey = "name:";
    private const string WorkplaceKey = "Workplace:";

    public const string WorkplacesFile = "docs/Agent_Workplaces.md";

    /// <summary>
    /// Reads every agent file. An agent whose file has no <c>Workplace:</c> line takes its types from its entry in
    /// <see cref="WorkplacesFile"/> (by file name), when there is one (spec FR-005, developer decision 2026-12-16).
    /// </summary>
    public static IReadOnlyList<AgentDefinition> ReadAll(string folder)
    {
        var dir = Path.Combine(folder, ".claude", "agents");
        if (!Directory.Exists(dir))
        {
            return [];
        }

        var listed = ReadWorkplaces(folder);
        return
        [
            .. Directory.EnumerateFiles(dir, "*.md")
                .Order(StringComparer.Ordinal)
                .Select(file =>
                {
                    var definition = Parse($"{AgentFolder}/{Path.GetFileName(file)}", File.ReadAllText(file));
                    return definition.WorkplaceTypes is null && listed.TryGetValue(Path.GetFileNameWithoutExtension(file).ToLowerInvariant(), out var types)
                        ? definition with { WorkplaceTypes = types }
                        : definition;
                }),
        ];
    }

    /// <summary>The entries of <see cref="WorkplacesFile"/>: <c>- &lt;agent&gt;: &lt;place&gt;[, &lt;place&gt;...]</c>, by agent file name.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> ReadWorkplaces(string folder)
    {
        var path = Path.Combine(folder, "docs", "Agent_Workplaces.md");
        var entries = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        if (!File.Exists(path))
        {
            return entries;
        }

        foreach (var match in File.ReadAllLines(path).Select(l => WorkplaceEntry().Match(l.Trim())).Where(m => m.Success))
        {
            if (TypesOf(match.Groups[2].Value) is { } types)
            {
                entries.TryAdd(match.Groups[1].Value.ToLowerInvariant(), types);
            }
        }

        return entries;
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

        return TypesOf(line[WorkplaceKey.Length..]);
    }

    /// <summary>A workplace list: split on commas and the word "and", normalized, no repeats; null when empty.</summary>
    private static IReadOnlyList<string>? TypesOf(string value)
    {
        var types = WorkplaceSeparator().Split(value)
            .Select(PlaceTypes.Normalize)
            .Where(t => t.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        return types.Count == 0 ? null : types;
    }

    [GeneratedRegex(@"^-\s+([a-z0-9][a-z0-9_-]*):\s*(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex WorkplaceEntry();

    [GeneratedRegex(@",|\band\b", RegexOptions.IgnoreCase)]
    private static partial Regex WorkplaceSeparator();
}
