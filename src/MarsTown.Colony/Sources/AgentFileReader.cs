namespace MarsTown.Colony.Sources;

/// <summary>Reads the agent definition files <c>.claude/agents/*.md</c> (research R4).</summary>
public static class AgentFileReader
{
    public const string AgentFolder = ".claude/agents";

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

    /// <summary>Parses one file's text; <paramref name="relativePath"/> is kept for warnings.</summary>
    public static AgentDefinition Parse(string relativePath, string text)
    {
        string? name = null;
        IReadOnlyList<string>? workplace = null;
        foreach (var line in text.Split('\n').Select(l => l.Trim()))
        {
            if (name is null && line.StartsWith("name:", StringComparison.Ordinal))
            {
                name = line["name:".Length..].Trim();
            }
            else if (workplace is null && line.StartsWith("Workplace:", StringComparison.Ordinal))
            {
                workplace = [line["Workplace:".Length..].Trim()];
            }
        }

        return new AgentDefinition(relativePath, name, workplace);
    }
}
