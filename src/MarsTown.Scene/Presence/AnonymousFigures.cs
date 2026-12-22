using System.Globalization;

namespace MarsTown.Scene;

/// <summary>
/// The anonymous agents' figures (017): one per row of <see cref="ColonyView.Anonymous"/>, with no house. The spot and
/// figure code sees them as agents after the named ones, each with one presence row and its object id as its name.
/// </summary>
internal static class AnonymousFigures
{
    /// <summary>The object id prefix of an anonymous figure: <c>anon:&lt;name&gt;:&lt;row&gt;</c>.</summary>
    internal const string Prefix = "anon:";

    private const string NoName = "anonymous";
    private const string Title = "Anonymous";
    private const string Separator = " · ";

    /// <summary>The named agents, then one agent with no house per anonymous row, named by its object id.</summary>
    internal static List<AgentView> WithAnonymous(ColonyView view) =>
        view.Anonymous.Count == 0
            ? [.. view.Agents]
            : [.. view.Agents, .. view.Anonymous.Select((row, i) => new AgentView(Id(row, i), null, null) { Presence = [row] })];

    /// <summary>True when <paramref name="agentIndex"/> of <see cref="WithAnonymous"/> is an anonymous figure.</summary>
    internal static bool IsAnonymous(ColonyView view, int agentIndex) => agentIndex >= view.Agents.Count;

    /// <summary>The object id of the <paramref name="index"/>-th anonymous row: its lower-case name, or "anonymous", and the index.</summary>
    internal static string Id(PresenceView row, int index) =>
        Prefix + (string.IsNullOrWhiteSpace(row.Name) ? NoName : row.Name.Trim().ToLowerInvariant()) + ":" + index.ToString(CultureInfo.InvariantCulture);

    /// <summary>The anonymous row an object id names; null for any other id or an index out of range.</summary>
    internal static PresenceView? Row(ColonyView view, string objectId)
    {
        if (!objectId.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return null;
        }

        var last = objectId.LastIndexOf(':');
        return int.TryParse(objectId[(last + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var i) && i < view.Anonymous.Count
            && Id(view.Anonymous[i], i) == objectId
            ? view.Anonymous[i]
            : null;
    }

    /// <summary>
    /// The hover text (FR-009): "Anonymous · name · branch at place", the name left out when there is none and the place
    /// when it is walking; cut to <see cref="SceneBuilder.AnonymousLabelWidth"/> by the shared <see cref="TextFit"/> rule.
    /// </summary>
    internal static string Text(PresenceView row)
    {
        var parts = new List<string> { Title };
        if (!string.IsNullOrWhiteSpace(row.Name))
        {
            parts.Add(row.Name.Trim());
        }

        if (!string.IsNullOrEmpty(row.Branch))
        {
            parts.Add(row.Branch);
        }

        var text = string.Join(Separator, parts);
        if (row.Animation != "walking" && row.Place is { } place)
        {
            text += " at " + place;
        }

        return TextFit.Fit(text, SceneBuilder.AnonymousLabelWidth);
    }
}
