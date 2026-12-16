using System.Globalization;

namespace MarsTown.Scene;

/// <summary>
/// Lays out the beacons of <see cref="ColonyView.Beacons"/> over their places (006 FR-015, FR-016): over an office or
/// the colony center a row centered above its roof, 38 px up, with a dotted stem down to the roof; at Watney's data
/// core, which sits at the top of the map with its label above it, a row to the right of the core and its label at
/// the height of its lid, with a dotted leader back to the core. A place that is not drawn sends its beacon to the
/// data core's row. Rows keep registration order, centers <see cref="Beacons.Pitch"/> apart.
/// </summary>
internal static class BeaconDrawing
{
    internal const string DataCore = "data-core";
    private const int Lift = 38;
    private const int CoreRowGap = 80;
    private const int CoreLidRadius = 18;
    private const string NeedsDecision = "needs a decision";

    /// <summary>The beacons' primitives, drawn after every object, and their hover labels.</summary>
    internal static (List<Primitive> Items, List<Primitive> Labels) Draw(ColonyView view)
    {
        var items = new List<Primitive>();
        var labels = new List<Primitive>();
        var shown = view.Beacons.Where(b => b.Count > 0).ToList();
        foreach (var row in shown.GroupBy(b => IsDrawn(view, b.Place) ? b.Place : DataCore))
        {
            var beacons = row.ToList();
            for (var i = 0; i < beacons.Count; i++)
            {
                var (center, stemFrom, stemTo) = Spot(view, row.Key, i, beacons.Count);
                var shapes = new Shapes(Beacons.Prefix + beacons[i].Kind, Beacons.Kind);
                Beacon(shapes, beacons[i], center, i == 0 || row.Key != DataCore ? (stemFrom, stemTo) : null);
                items.AddRange(shapes.Items);
                labels.AddRange(shapes.Labels);
            }
        }

        return (items, labels);
    }

    private static void Beacon(Shapes s, BeaconView beacon, Point2 center, (Point2 From, Point2 To)? stem)
    {
        var rx = Beacons.HalfWidth(beacon.Kind, beacon.Count);
        var color = Beacons.Color(beacon.Kind);
        if (stem is { } line)
        {
            s.Line("beacon_stem", line.From, line.To, color, dashed: true);
        }

        var points = Beacons.Shape(beacon.Kind, center, rx, Beacons.Radius);
        s.Polygon(Beacons.ShapePart, points, Fill.Solid, color, Palette.Edge);
        var count = beacon.Count.ToString(CultureInfo.InvariantCulture);
        var (width, height) = BitmapFont.Measure(count, 1);
        var textY = center.Y - (height / 2) + (beacon.Kind == "scrooge-finding" ? 4 : 0);
        s.Text("beacon_count", count, new Point2(center.X - (width / 2), textY), 1, Palette.Background);
        s.Label(Beacons.ShortName(beacon.Kind, beacon.Label), center.X, points.Min(p => p.Y) - 3, color, Palette.LabelText);
    }

    /// <summary>The center of the <paramref name="index"/>-th of <paramref name="count"/> beacons at <paramref name="place"/>, and its stem.</summary>
    private static (Point2 Center, Point2 StemFrom, Point2 StemTo) Spot(ColonyView view, string place, int index, int count)
    {
        if (place == DataCore)
        {
            var top = Layout.Project(Layout.DataCoreTile.X, Layout.DataCoreTile.Y);
            var lid = top.Y + (Layout.TileHeight / 2) - 8 - 30;
            var first = new Point2(top.X + CoreRowGap, lid);
            return (first with { X = first.X + (index * Beacons.Pitch) }, new Point2(top.X + CoreLidRadius + 3, lid), new Point2(first.X - Beacons.Radius - 4, lid));
        }

        var roof = RoofTop(view, place);
        var x = roof.X + (int)Math.Round((index - ((count - 1) / 2.0)) * Beacons.Pitch);
        return (new Point2(x, roof.Y - Lift), new Point2(x, roof.Y - Lift + Beacons.Radius + 2), new Point2(x, roof.Y));
    }

    /// <summary>The middle X and the top Y of a drawn place's roof.</summary>
    private static Point2 RoofTop(ColonyView view, string place)
    {
        if (place == ColonyCenterDrawing.Place)
        {
            var high = Shapes.Diamond(Layout.ColonyCenterTile, Layout.ColonyCenterSize, 18);
            return new Point2(high[0].X, high.Min(p => p.Y));
        }

        var anchor = WorkplaceDrawing.LabelAnchor(place);
        return anchor with { Y = anchor.Y + Shapes.LabelGap - 8 };
    }

    /// <summary>True when the scene draws <paramref name="place"/>: the data core and the colony center always, an office when a known agent lists it.</summary>
    internal static bool IsDrawn(ColonyView view, string place) =>
        place is DataCore or ColonyCenterDrawing.Place
        || (Layout.WorkplaceTile(place) is not null && WorkplaceDrawing.IsDrawn(view, place));

    /// <summary>The tooltip chip of the beacon of <paramref name="kind"/>: its count, the findings that need a decision, a place not drawn.</summary>
    internal static string? Tooltip(ColonyView view, string kind)
    {
        var beacon = view.Beacons.FirstOrDefault(b => b.Kind == kind);
        if (beacon is null)
        {
            return null;
        }

        var text = beacon.Count.ToString(CultureInfo.InvariantCulture) + " open";
        if (beacon.NeedsDecision > 0)
        {
            text += $", {beacon.NeedsDecision.ToString(CultureInfo.InvariantCulture)} {NeedsDecision}";
        }

        if (!IsDrawn(view, beacon.Place))
        {
            text += $". Belongs over {PlaceName(beacon.Place)}, which is not on the map";
        }

        return text + ". Click to open the list";
    }

    private static string PlaceName(string place) => place switch
    {
        "audit-office" => "the audit office",
        "review-office" => "the review office",
        _ => place,
    };
}
