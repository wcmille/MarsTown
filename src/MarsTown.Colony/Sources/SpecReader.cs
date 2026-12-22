using System.Globalization;
using System.Text.RegularExpressions;
using MarsTown.Colony.Model;

namespace MarsTown.Colony.Sources;

/// <summary>Reads the <c>specs/*/</c> folders of the opened folder and parses what the model needs from them.</summary>
public static partial class SpecReader
{
    public const string StatusMissing = "status-missing";
    public const string StatusUnrecognized = "status-unrecognized";
    private const string TitlePrefix = "# Feature Specification:";
    private const string StatusPrefix = "**Status**:";
    private static readonly string[] PlannedWords = ["Planned", "In progress", "Built", "Implemented", "Done"];

    public static IReadOnlyList<SpecFolder> ReadAll(string folder)
    {
        if (!SpecLayout.HasSpecs(folder))
        {
            return [];
        }

        return
        [
            .. Directory.EnumerateDirectories(SpecLayout.SpecsFolder(folder))
                .Select(dir => new SpecFolder(
                    Path.GetFileName(dir),
                    ReadIfPresent(Path.Combine(dir, SpecLayout.SpecFileName)),
                    File.Exists(Path.Combine(dir, SpecLayout.PlanFileName)),
                    ReadIfPresent(Path.Combine(dir, SpecLayout.TasksFileName))))
                .OrderBy(s => s.Id, StringComparer.Ordinal),
        ];
    }

    /// <summary>The text of spec folder <paramref name="id"/>'s <c>spec.md</c> in <paramref name="folder"/>, or null when it has none.</summary>
    public static string? ReadSpec(string folder, string id) => ReadIfPresent(SpecLayout.SpecFile(folder, id));

    /// <summary>
    /// Status from the first <c>**Status**:</c> line (research R2): the first word, any case, optionally followed by a
    /// date and notes. Draft stays Draft; Planned, In progress, Built, Implemented (a synonym of Built) and Done count as
    /// Planned (past the developer's gate; the stage still follows the artifacts). Anything else, or no line, is Draft with a warning code.
    /// </summary>
    public static StatusLine ParseStatus(string? specText)
    {
        var line = LinesOf(specText).FirstOrDefault(l => l.StartsWith(StatusPrefix, StringComparison.Ordinal));
        if (line is null)
        {
            return new StatusLine(FeatureStatus.Draft, null, StatusMissing);
        }

        var text = line[StatusPrefix.Length..].Trim();
        if (StartsWithWord(text, "Draft"))
        {
            return new StatusLine(FeatureStatus.Draft, text, null);
        }

        return PlannedWords.Any(word => StartsWithWord(text, word))
            ? new StatusLine(FeatureStatus.Planned, text, null)
            : new StatusLine(FeatureStatus.Draft, text, StatusUnrecognized);
    }

    /// <summary>Done and remaining task lines, <c>- [ ] T001</c> or <c>- [x] T001</c> (research R3).</summary>
    public static TaskCounts CountTasks(string? tasksText)
    {
        var done = 0;
        var remaining = 0;
        foreach (var line in LinesOf(tasksText))
        {
            var match = TaskLine().Match(line);
            if (!match.Success)
            {
                continue;
            }

            if (match.Groups[1].Value == " ")
            {
                remaining++;
            }
            else
            {
                done++;
            }
        }

        return new TaskCounts(done, remaining);
    }

    /// <summary>
    /// Stage from the files present and the done count (research R3): spec only is blueprint, a plan makes it a
    /// hologram, a tasks file an annotated hologram, and a done task makes it solid.
    /// </summary>
    public static string StageOf(SpecFolder spec)
    {
        if (spec.TasksText is not null)
        {
            return CountTasks(spec.TasksText).Done > 0 ? Stage.Solid : Stage.AnnotatedHologram;
        }

        return spec.HasPlan ? Stage.Hologram : Stage.Blueprint;
    }

    /// <summary>The number prefix of a spec folder name, or null.</summary>
    public static int? NumberOf(string id)
    {
        var dash = id.IndexOf('-', StringComparison.Ordinal);
        return dash > 0 && int.TryParse(id.AsSpan(0, dash), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }

    /// <summary>True when <paramref name="feature"/> names the spec folder <paramref name="id"/>: its full name or its number (<c>002</c>, <c>2</c>).</summary>
    public static bool Names(string id, string feature)
    {
        if (id == feature)
        {
            return true;
        }

        var number = int.TryParse(feature, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : NumberOf(feature);
        return number is not null && NumberOf(id) == number;
    }

    /// <summary>The spec folder <paramref name="feature"/> names in <paramref name="folder"/>: by full name first, then by number.</summary>
    public static string? FindFolder(string folder, string feature) =>
        FindNamed([.. ReadAll(folder).Select(s => s.Id)], id => id, feature);

    /// <summary>The item whose spec folder <paramref name="feature"/> names: by full name first, then by number (<see cref="Names"/>).</summary>
    public static T? FindNamed<T>(IReadOnlyList<T> items, Func<T, string> idOf, string feature)
        where T : class =>
        items.FirstOrDefault(item => idOf(item) == feature) ?? items.FirstOrDefault(item => Names(idOf(item), feature));

    /// <summary>The title after <c># Feature Specification:</c>; else the folder name without its number prefix.</summary>
    public static string NameOf(SpecFolder spec)
    {
        var title = LinesOf(spec.SpecText).FirstOrDefault(l => l.StartsWith(TitlePrefix, StringComparison.Ordinal));
        if (title is not null)
        {
            return title[TitlePrefix.Length..].Trim();
        }

        return NumberOf(spec.Id) is null ? spec.Id : spec.Id[(spec.Id.IndexOf('-', StringComparison.Ordinal) + 1)..];
    }

    private static IEnumerable<string> LinesOf(string? text) =>
        (text ?? string.Empty).Split('\n').Select(l => l.TrimEnd('\r'));

    private static bool StartsWithWord(string text, string word) =>
        text.StartsWith(word, StringComparison.OrdinalIgnoreCase)
        && (text.Length == word.Length || !char.IsLetter(text[word.Length]));

    private static string? ReadIfPresent(string path) => File.Exists(path) ? File.ReadAllText(path) : null;

    [GeneratedRegex(@"^\s*- \[( |x|X)\] T\d+")]
    private static partial Regex TaskLine();
}
