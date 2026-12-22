using System.Globalization;

namespace MarsTown.Scene;

/// <summary>
/// The agent and presence row a figure's object id (<c>agent:Name[:row]</c>) names, for the figure label and the hover
/// text; each decides for itself which row to show when the id names none.
/// </summary>
internal static class FigureId
{
    /// <summary>The agent the id's second part names, ignoring case; null when it names none.</summary>
    public static AgentView? Agent(ColonyView view, string objectId) =>
        objectId.Split(':').ElementAtOrDefault(1) is { } name
            ? view.Agents.FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase))
            : null;

    /// <summary>The presence row of <paramref name="agent"/> the id's third part indexes, when it is a whole number in range; otherwise null.</summary>
    public static PresenceView? Row(AgentView agent, string objectId)
    {
        var parts = objectId.Split(':');
        return parts.Length > 2 && int.TryParse(parts[2], CultureInfo.InvariantCulture, out var i) && i >= 0 && i < agent.Presence.Count
            ? agent.Presence[i]
            : null;
    }
}
