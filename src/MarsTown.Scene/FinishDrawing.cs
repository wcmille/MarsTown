namespace MarsTown.Scene;

/// <summary>Feature 012: a finished building has lit windows on its walls and a flag on its roof (FR-014).</summary>
internal static class FinishDrawing
{
    private const int FlagPole = 12;

    /// <summary>Every task done and merged: tentative floors never count (plan A2).</summary>
    internal static bool IsFinished(FeatureView f) => !f.PlaceholderHeight && f.TasksDone > 0 && f.TasksRemaining <= 0;

    /// <summary>
    /// Two lit windows on each visible wall and a flag on the roof of a finished building of <paramref name="height"/> pixels.
    /// When <paramref name="open"/> (an agent inside, FR-021) the windows are on the back walls, edged in the interior color,
    /// and the flag stands on the back top corner, as it does beside a roof that is <paramref name="numbered"/> (FR-024).
    /// </summary>
    internal static void Draw(MapObject o, int height, bool open, bool numbered)
    {
        var ground = BuildingDrawing.Body(o);
        var windowHeight = Math.Clamp(height / 2, 1, 6);
        var bottom = (height - windowHeight) / 2;
        var walls = open ? Shapes.BackFaces(ground) : Shapes.FrontFaces(ground);
        var edge = open ? Palette.InteriorEdge : Palette.Window;
        foreach (var (from, to) in walls)
        {
            foreach (var (start, end) in new[] { (2, 4), (6, 8) })
            {
                Point2[] window =
                [
                    Shapes.OnWall(from, to, start, 10, bottom),
                    Shapes.OnWall(from, to, end, 10, bottom),
                    Shapes.OnWall(from, to, end, 10, bottom + windowHeight),
                    Shapes.OnWall(from, to, start, 10, bottom + windowHeight),
                ];
                o.Body.Polygon("window", window, Fill.Solid, Palette.Window, edge);
            }
        }

        var roof = BuildingDrawing.Body(o, height);
        // The panel reaches the sides of a numbered roof, never its corners: the flag stands on the highest one.
        var foot = numbered ? roof.MinBy(p => p.Y) : open ? MapFrame.Apex(roof) : new Point2((roof[0].X + roof[2].X) / 2, (roof[0].Y + roof[2].Y) / 2);
        var tip = foot with { Y = foot.Y - FlagPole };
        o.Body.Line("roof_flag_pole", foot, tip, Palette.FlagPole);
        o.Body.Polygon("roof_flag", [tip, new(tip.X + 9, tip.Y + 3), new(tip.X, tip.Y + 6)], Fill.Solid, Palette.Done, Palette.Done);
    }
}
