using System.Globalization;

namespace MarsTown.Scene;

/// <summary>
/// Feature 014's findings tag (FR-013, workplaces.png panel 3, approved 2026-12-16): on the place that lists Scrooge's
/// open findings, a feature's building or the audit office, a box "N findings" above the place's label, then one row
/// with a "!" mark and the word "decision" for each finding that needs one, at most three, then "+N more decisions".
/// The rows name the finding's id; the title is data and is not drawn. The tag is an object of its own, so the
/// place's own drawing is unchanged.
/// </summary>
internal static class FindingsDrawing
{
    internal const int MaxDecisionRows = 3;
    private const int MaxIdChars = 16;
    private const int PadX = 5;
    private const int PadY = 3;
    private const int Gap = 2;
    private const int MarkWidth = 12;

    internal static IEnumerable<MapObject> Tags(ColonyView view, Dictionary<string, int> features)
    {
        foreach (var place in view.Findings)
        {
            if (Anchor(view, place.PlaceId, features) is { } at)
            {
                yield return Tag(place, at.Tile, at.Size, at.Label);
            }
        }
    }

    /// <summary>The tile, size and label anchor of a drawn place: a feature's building or a drawn office; null otherwise.</summary>
    private static (Tile Tile, int Size, Point2 Label)? Anchor(ColonyView view, string place, Dictionary<string, int> features)
    {
        if (MapPlaces.BuildingOf(place, features) is int b)
        {
            return (Layout.BuildingTile(b), Layout.BuildingSize, BuildingDrawing.LabelAnchor(view.Features[b], b));
        }

        return WorkplaceDrawing.IsDrawn(view, place) && Layout.WorkplaceTile(place) is { } tile
            ? (tile, Layout.WorkplaceSize, WorkplaceDrawing.LabelAnchor(place))
            : null;
    }

    /// <summary>The lines of the tag, top first: the count, the decision rows and the rest.</summary>
    internal static List<(string Text, bool Decision)> Lines(PlaceFindingsView place)
    {
        var count = place.Findings.Count;
        var lines = new List<(string, bool)> { (count == 1 ? "1 finding" : count.ToString(CultureInfo.InvariantCulture) + " findings", false) };
        var decisions = place.Findings.Where(f => f.NeedsDecision).ToList();
        lines.AddRange(decisions.Take(MaxDecisionRows).Select(f => ("decision · " + Layout.Shorten(f.Id, MaxIdChars).Text, true)));
        if (decisions.Count > MaxDecisionRows)
        {
            lines.Add(("+" + (decisions.Count - MaxDecisionRows).ToString(CultureInfo.InvariantCulture) + " more decisions", false));
        }

        return lines;
    }

    private static MapObject Tag(PlaceFindingsView place, Tile tile, int size, Point2 label)
    {
        var o = new MapObject("findings:" + place.PlaceId, "findings", tile, size);
        var lines = Lines(place);
        var lineHeight = BitmapFont.Measure("0", 1).Height + (2 * PadY);
        var width = lines.Max(l => BitmapFont.Measure(l.Text, 1).Width + (l.Decision ? MarkWidth : 0)) + (2 * PadX);
        var labelTop = label.Y - lineHeight;
        var top = labelTop - 4 - (lines.Count * (lineHeight + Gap));
        var left = label.X - (width / 2);
        for (var i = 0; i < lines.Count; i++)
        {
            var (text, decision) = lines[i];
            var y = top + (i * (lineHeight + Gap));
            o.Overlay.Polygon(i == 0 ? "findings_box" : "decision_box", Shapes.Rect(left, y, width, lineHeight), Fill.Solid, Palette.LabelBox, Palette.Cutaway);
            var x = left + PadX;
            if (decision)
            {
                var center = new Point2(x + 4, y + (lineHeight / 2));
                o.Overlay.Polygon("decision_mark", Shapes.Ellipse(center, 5, 5), Fill.Solid, Palette.Cutaway, Palette.Cutaway);
                o.Overlay.Text("decision_bang", "!", new Point2(center.X - (BitmapFont.Measure("!", 1).Width / 2), y + PadY), 1, Palette.Background);
                x += MarkWidth;
            }

            o.Overlay.Text(i == 0 ? "findings_count" : decision ? "decision_row" : "decision_more", text, new Point2(x, y + PadY), 1, Palette.LabelText);
        }

        return o;
    }
}
