namespace MarsTown.Scene;

/// <summary>
/// The hover label of an agent figure that has none of its own (hover.png panel 6, G3): "Name · state", or the name
/// alone for a figure without a presence row; above the figure's head.
/// </summary>
internal static class FigureLabels
{
    internal static void Add(IEnumerable<MapObject> objects, ColonyView view)
    {
        foreach (var o in objects.Where(o => o.Kind == "agent" && o.Body.Labels.Count == 0 && o.Overlay.Labels.Count == 0))
        {
            var body = o.Body.Items.OfType<PolygonPrimitive>().Where(p => p.Part is "agent" or "agent_lying" or "agent_head").SelectMany(p => p.Points).ToList();
            if (body.Count == 0)
            {
                continue;
            }

            var centerX = (body.Min(p => p.X) + body.Max(p => p.X)) / 2;
            o.Overlay.Label(Text(o.Id, view), centerX, body.Min(p => p.Y) - 4, Palette.LabelBorder, Palette.LabelText);
        }
    }

    private static string Text(string objectId, ColonyView view)
    {
        if (AnonymousFigures.Row(view, objectId) is { } anonymous)
        {
            return AnonymousFigures.Text(anonymous);
        }

        var agent = FigureId.Agent(view, objectId);
        if (agent is null)
        {
            return objectId.Split(':').ElementAtOrDefault(1) ?? objectId;
        }

        var row = FigureId.Row(agent, objectId) ?? (agent.Presence.Count > 0 ? agent.Presence[0] : null);
        return row is null || string.IsNullOrEmpty(row.State) ? agent.Name : $"{agent.Name} · {row.State}";
    }
}
