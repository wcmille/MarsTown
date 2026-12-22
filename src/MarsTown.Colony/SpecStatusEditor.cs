using System.Text;
using System.Text.RegularExpressions;
using MarsTown.Colony.Permissions;
using MarsTown.Colony.Sources;

namespace MarsTown.Colony;

/// <summary>The outcome of a status-line edit: the spec folder, and the reason when it was refused.</summary>
public sealed record StatusEdit(string Feature, string? RefusedReason)
{
    public bool Refused => RefusedReason is not null;
}

/// <summary>
/// The only place the game edits a spec's status line (FR-013): the <c>**Status**:</c> line only, newline style
/// and byte-order mark kept, left uncommitted. Only the commander may edit it; for anyone else the file is unchanged.
/// </summary>
public static partial class SpecStatusEditor
{
    public const string RefusalReason = "only the commander may edit a spec's status line";

    /// <exception cref="ActionInputException">No spec folder for the feature, its spec has no status line, or the status text contains a newline.</exception>
    public static StatusEdit SetStatus(string folder, string feature, Actor actor, string statusText)
    {
        var id = SpecReader.FindFolder(folder, feature) ?? throw new ActionInputException($"no spec folder for feature '{feature}'");
        if (actor != Actor.Commander)
        {
            return new StatusEdit(id, RefusalReason);
        }

        if (statusText.AsSpan().IndexOfAny('\r', '\n') >= 0)
        {
            throw new ActionInputException("status text must not contain newlines");
        }

        var path = SpecLayout.SpecFile(folder, id);
        if (!File.Exists(path))
        {
            throw new ActionInputException($"{SpecLayout.RelativeFolder(id)} has no {SpecLayout.SpecFileName}");
        }

        var bytes = File.ReadAllBytes(path);
        var bom = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble);
        var text = new UTF8Encoding(false).GetString(bom ? bytes[3..] : bytes);
        if (!StatusLine().IsMatch(text))
        {
            throw new ActionInputException($"{SpecLayout.RelativeSpecFile(id)} has no **Status**: line");
        }

        var edited = StatusLine().Replace(text, _ => $"**Status**: {statusText}", 1);
        File.WriteAllText(path, edited, new UTF8Encoding(bom));
        return new StatusEdit(id, null);
    }

    [GeneratedRegex(@"(?m)^\*\*Status\*\*:[^\r\n]*")]
    private static partial Regex StatusLine();
}
