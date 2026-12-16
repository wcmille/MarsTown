namespace MarsTown.Colony.Sources;

/// <summary>One <c>specs/*/</c> folder as read from disk (data-model.md <c>SpecFolder</c>).</summary>
public sealed record SpecFolder(string Id, string? SpecText, bool HasPlan, string? TasksText);

/// <summary>A spec's status: Draft or Planned, the raw text, and a warning code when the line is missing or odd.</summary>
public sealed record StatusLine(string Status, string? Text, string? WarningCode);

/// <summary>Task lines done and not done.</summary>
public sealed record TaskCounts(int Done, int Remaining)
{
    public int Total => Done + Remaining;
}

/// <summary>
/// One agent definition file. <see cref="Name"/> is null when the front matter has no name;
/// <see cref="WorkplaceTypes"/> is null when the file has no <c>Workplace:</c> line.
/// </summary>
public sealed record AgentDefinition(string RelativePath, string? Name, IReadOnlyList<string>? WorkplaceTypes);

/// <summary>What git says about the opened folder (data-model.md <c>GitState</c>).</summary>
public sealed record GitState(bool IsRepository);

/// <summary>Everything the deriver reads; the deriver itself does no input or output.</summary>
public sealed record ColonySources(
    IReadOnlyList<SpecFolder> Specs,
    IReadOnlyList<AgentDefinition> Agents,
    GitState Git,
    StoreState Store);
