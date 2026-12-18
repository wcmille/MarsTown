using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>
/// Spec 005 US8 and US9 (T066): several agents at a building, an office, the colony center and in front of one house,
/// and four walking figures, one at each frame of the walk. Until the developer approves an image it stays in
/// Golden/candidates/ and its test is skipped by name.
/// </summary>
public class SpotGoldenTests
{
    private const string Awaiting = "awaiting developer approval of the candidate image in Golden/candidates/";
    private const string Site = "construction-site:001-alpha";

    private static readonly FeatureView Alpha = new("001-alpha", 1, "Alpha", "Planned", true, "solid", 3, 5, false, 0.375);

    private static PresenceView Working(string place, int path) =>
        new("working", "welding", place, false, null, null) { WorktreePath = $"C:/w/{path}" };

    private static AgentView Agent(string name, params PresenceView[] rows) =>
        new(name, "house:" + name.ToLowerInvariant(), null) { Presence = [.. rows], WorkplaceTypes = ["review-office"] };

    private static ColonyView View(params AgentView[] agents) =>
        ColonyView.Empty with { ModelVersion = 1, Features = [Alpha], Agents = agents, PresenceAt = "2026-12-16T10:00:05.000Z" };

    private static ColonyView Crowd() => View(
        Agent("Hodor", Working(Site, 1), Working(Site, 2), Working(Site, 3), Working("review-office", 4)),
        Agent("Floyd", Working(Site, 5), Working(Site, 6), Working("review-office", 7), Working("colony-center", 8)),
        Agent("Wright", Working(Site, 9), Working("review-office", 10), Working("colony-center", 11)),
        Agent("Xavier", Working("review-office", 12), Working("colony-center", 13)),
        Agent("Scrooge", Working("nowhere", 14), Working("nowhere", 15), Working("nowhere", 16)));

    /// <summary>Four agents walking from their houses to the building, begun 125 milliseconds apart.</summary>
    private static ColonyView Walkers()
    {
        string[] names = ["Hodor", "Floyd", "Wright", "Xavier"];
        return View([.. names.Select((name, k) =>
        {
            var walk = new WalkView("house:" + name, Site, $"2026-12-16T10:00:00.{k * 125:000}Z", "2026-12-16T10:00:10.000Z");
            return Agent(name, new PresenceView("walking", "walking", Site, false, walk, null));
        })]);
    }

    private static byte[] Render(ColonyView view) => SceneImage.Png(SceneBuilder.Build(view));

    internal static readonly Dictionary<string, Func<byte[]>> Images = new()
    {
        ["spots-crowd"] = () => Render(Crowd()),
        ["walk-frames"] = () => Render(Walkers()),
    };

    [Fact(Skip = Awaiting)]
    public void A_crowded_building_and_office_match_the_approved_golden() => Compare("spots-crowd");

    [Fact(Skip = Awaiting)]
    public void The_four_walk_frames_match_the_approved_golden() => Compare("walk-frames");

    private static void Compare(string name) => GoldenTests.CompareWithGolden(name, Images[name]());

    [Fact]
    public void Every_candidate_render_repeats()
    {
        foreach (var (name, render) in Images)
        {
            var png = render();
            Assert.Equal(png, render());
            File.WriteAllBytes(Path.Combine(AppContext.BaseDirectory, name + ".actual.png"), png);
        }
    }
}
