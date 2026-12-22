namespace MarsTown.Scene;

/// <summary>A figure to draw in its pose: where its feet are, its body color, the name whose initial it carries (none for an anonymous agent), its walk frame and walk direction.</summary>
internal sealed record FigurePose(MapObject Object, Point2 Feet, Rgba Color, string? Name, int Frame, Func<(double X, double Y)> Direction);

/// <summary>
/// What one presence animation means on the map, by its name in the colony JSON (005's animation table): whether the
/// figure sleeps inside its house or walks between two ends, and how its pose is drawn, by shape and a text tag, never
/// by color alone (005 research R7). A name not in the table welds, as a working agent does. A new animation adds one
/// entry to <see cref="Of"/>.
/// </summary>
/// <param name="Sleeps">True for a figure lying inside its house: it stands at no place, takes no farm tile and is dropped for an anonymous agent.</param>
/// <param name="Walks">True for a figure on its way between two ends, placed on the line between them by the time.</param>
/// <param name="Draw">Draws the pose at the figure's feet.</param>
internal sealed record AnimationLook(bool Sleeps, bool Walks, Action<FigurePose> Draw)
{
    internal const string SleepingTag = "zZZ";
    internal const string WalkingTag = ">>";
    internal const string WeldingTag = "*";
    internal const string WaitingTag = "?";

    private const int FootprintStep = 6;

    private static readonly AnimationLook Working = new(Sleeps: false, Walks: false, Welding);

    private static readonly Dictionary<string, AnimationLook> Table = new(StringComparer.Ordinal)
    {
        ["sleeping"] = new(Sleeps: true, Walks: false, Sleeping),
        ["walking"] = new(Sleeps: false, Walks: true, Walking),
        ["standing_with_question_mark"] = new(Sleeps: false, Walks: false, Waiting),
        ["welding"] = Working,
    };

    /// <summary>The look of <paramref name="animation"/>: lying in the house with zZZ, walking with >> and footprints, standing with ? in a bubble, or welding with * and sparks for any other name.</summary>
    internal static AnimationLook Of(string animation) => Table.GetValueOrDefault(animation, Working);

    /// <summary>True when the figure stands at its place: neither walking nor asleep.</summary>
    internal bool Stands => !Sleeps && !Walks;

    /// <summary>Lying on the floor inside the house, with zZZ above the opening (005 FR-017); a sleeper with no name welds.</summary>
    private static void Sleeping(FigurePose p)
    {
        if (p.Name is not { } name)
        {
            Welding(p);
            return;
        }

        var (o, feet) = (p.Object, p.Feet);
        var eavesTop = MapFrame.Apex(o.Frame.Diamond(o.Tile, 1, AgentDrawing.HouseWallHeight));
        o.Body.Polygon("agent_shadow", Shapes.Ellipse(feet with { Y = feet.Y - 1 }, 12, 3), Fill.Solid, Palette.Shadow, Palette.Shadow);
        o.Body.Polygon("agent_lying", Shapes.Rect(feet.X - 8, feet.Y - 7, 16, 6), Fill.Solid, p.Color, Palette.Edge);
        o.Body.Polygon("agent_head", Shapes.Ellipse(new Point2(feet.X + 12, feet.Y - 4), 4, 4), Fill.Solid, Palette.Helmet, Palette.Edge);
        o.Body.Text("agent_initial", name[..1].ToUpperInvariant(), new Point2(feet.X - 2, feet.Y - 7), 1, Palette.Visor);
        var (width, _) = BitmapFont.Measure(SleepingTag, 1);
        o.Overlay.Text("state_tag", SleepingTag, new Point2(eavesTop.X - (width / 2), eavesTop.Y - 30), 1, Palette.LabelText);
    }

    /// <summary>
    /// A walking figure in one of its 4 frames (the plain figure, a step on one foot with the body raised, both feet down,
    /// and a step on the other foot), with footprints behind it and >> above it.
    /// </summary>
    private static void Walking(FigurePose p)
    {
        var (o, feet) = (p.Object, p.Feet);
        AgentDrawing.Standing(o, feet, p.Color, p.Name, lift: p.Frame % 2);
        if (p.Frame is 1 or 2)
        {
            Leg(o, feet.X - 5, feet.Y);
        }

        if (p.Frame is 2 or 3)
        {
            Leg(o, feet.X + 2, feet.Y);
        }

        Footprints(o, feet, p.Direction());
        Tag(o, WalkingTag, feet);
    }

    /// <summary>Standing in a dashed ring, waiting for a decision, with ? in a bubble above.</summary>
    private static void Waiting(FigurePose p)
    {
        var (o, feet) = (p.Object, p.Feet);
        o.Body.Polygon("wait_ring", Shapes.Ellipse(feet, 11, 4), Fill.Outline, Palette.Cutaway, Palette.Cutaway, dashed: true);
        AgentDrawing.Standing(o, feet, p.Color, p.Name);
        var (width, height) = BitmapFont.Measure(WaitingTag, 1);
        o.Body.Polygon("bubble", Shapes.Rect(feet.X - (width / 2) - 3, feet.Y - 40, width + 6, height + 6), Fill.Solid, Palette.LabelBox, Palette.LabelText);
        Tag(o, WaitingTag, feet);
    }

    /// <summary>Standing at work with two sparks and *.</summary>
    private static void Welding(FigurePose p)
    {
        var (o, feet) = (p.Object, p.Feet);
        AgentDrawing.Standing(o, feet, p.Color, p.Name);
        o.Body.Polygon("spark", Spark(feet.X + 9, feet.Y - 10), Fill.Solid, Palette.InProgress, Palette.InProgress);
        o.Body.Polygon("spark", Spark(feet.X + 13, feet.Y - 14), Fill.Solid, Palette.InProgress, Palette.InProgress);
        Tag(o, WeldingTag, feet);
    }

    private static void Leg(MapObject o, int x, int footY) =>
        o.Body.Polygon("agent_leg", Shapes.Rect(x, footY - 3, 3, 3), Fill.Solid, Palette.Edge, Palette.Edge);

    /// <summary>The state's text tag above the figure's head.</summary>
    private static void Tag(MapObject o, string tag, Point2 feet)
    {
        var (width, _) = BitmapFont.Measure(tag, 1);
        o.Body.Text("state_tag", tag, new Point2(feet.X - (width / 2), feet.Y - 37), 1, Palette.LabelText);
    }

    /// <summary>Three footprints behind a walking figure, against its direction of travel.</summary>
    private static void Footprints(MapObject o, Point2 feet, (double X, double Y) direction)
    {
        for (var k = 1; k <= 3; k++)
        {
            var x = feet.X - (int)Math.Round(direction.X * FootprintStep * (k + 1), MidpointRounding.AwayFromZero);
            var y = feet.Y - (int)Math.Round(direction.Y * FootprintStep * (k + 1), MidpointRounding.AwayFromZero);
            o.Body.Polygon("footprint", [new(x - 2, y), new(x, y - 1), new(x + 2, y), new(x, y + 1)], Fill.Solid, Palette.Edge, Palette.Edge);
        }
    }

    private static Point2[] Spark(int x, int y) => [new(x, y - 3), new(x + 2, y), new(x, y + 3), new(x - 2, y)];
}
