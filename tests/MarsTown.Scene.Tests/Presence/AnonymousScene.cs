using MarsTown.Scene.Menu;
using MarsTown.Scene.Sprites;

namespace MarsTown.Scene.Tests.Presence;

/// <summary>Shared builders for the 017 scene tests: a colony with one feature, a farm of two plots, and anonymous rows.</summary>
internal static class AnonymousScene
{
    public const string Site = "construction-site:004-map-ui-shell";
    public const string Now = "2026-12-22T07:00:05.000Z";
    public const string PlotA = "src/A.cs";
    public const string PlotB = "src/B.cs";

    public static readonly FeatureView Feature = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);

    public static readonly FarmLayer Farm = new(null, [Pane(PlotA, 0, 0.5), Pane(PlotB, 0.5, 1)]);

    private static FarmMark Pane(string plot, double u0, double u1) =>
        new(FarmMarkKind.Pane, [new(u0, 0), new(u1, 0), new(u1, 1), new(u0, 1)], new Rgba(0x5d, 0xd6, 0xa2)) { Plot = plot };

    public static PresenceView Row(string? place, int path = 0, string animation = "welding", WalkView? walk = null, string? file = null, string? name = "explore", bool inside = false) =>
        new(animation switch { "welding" => "working", "standing_with_question_mark" => "waiting_for_decision", _ => animation }, animation, place, inside, walk, name ?? "Anonymous")
        {
            WorktreePath = "C:/w/" + path.ToString("00", System.Globalization.CultureInfo.InvariantCulture),
            Branch = "b" + path.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Name = name,
            File = file,
        };

    public static PresenceView Named(string? place, int path = 0) =>
        new("working", "welding", place, false, null, null) { WorktreePath = "C:/w/" + path.ToString("00", System.Globalization.CultureInfo.InvariantCulture) };

    public static AgentView Agent(string name, params PresenceView[] rows) =>
        new(name, "house:" + name.ToLowerInvariant(), null) { Presence = [.. rows] };

    public static Scene Build(PresenceView[] anonymous, AgentView[]? agents = null, int view = 0, string at = Now, FarmLayer? farm = null) => SceneBuilder.Build(
        ColonyView.Empty with { Features = [Feature], Agents = agents ?? [], Anonymous = [.. anonymous], PresenceAt = at },
        [], farm, EmptySpriteSet.Instance, SceneSize.Default, new SceneOptions { View = view });

    /// <summary>The feet of each figure by object id, from the middle of its shadow.</summary>
    public static SortedDictionary<string, Point2> Feet(Scene scene) => new(
        scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Part == "agent_shadow")
            .ToDictionary(p => p.ObjectId, p => new Point2((p.Points.Min(q => q.X) + p.Points.Max(q => q.X)) / 2, (p.Points.Min(q => q.Y) + p.Points.Max(q => q.Y)) / 2)),
        StringComparer.Ordinal);

    public static Dictionary<string, Point2> AnonymousFeet(Scene scene) =>
        Feet(scene).Where(f => f.Key.StartsWith("anon:", StringComparison.Ordinal)).ToDictionary(f => f.Key, f => f.Value, StringComparer.Ordinal);
}
