using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>
/// Spec 005 US7 (T045): a sleeper inside its house with the roof cut away beside an empty house, and the moment a walk
/// home ends (at the door, roof on; then inside, roof cut away), rendered through <see cref="SceneImage"/> (mockup
/// docs/mockups/2026-12-16/sleeping.png, approved 2026-12-16; one figure per house). Each image is a candidate in
/// Golden/candidates/ and its test is skipped by name until it is promoted.
/// </summary>
public class SleepingGoldenTests
{
    private const string Awaiting = "awaiting developer approval of the candidate image in Golden/candidates/";
    private const string Site = "construction-site:001-alpha";
    private const string WalkEnds = "2026-12-16T10:00:10.000Z";

    private static readonly FeatureView Alpha = new("001-alpha", 1, "Alpha", "Planned", true, "solid", 3, 5, false, 0.375);

    private static readonly PresenceView Asleep = new("sleeping", "sleeping", null, false, null, null);

    private static readonly PresenceView AtTheDoor =
        new("walking", "walking", null, false, new WalkView(Site, "house:hodor", "2026-12-16T10:00:00.000Z", WalkEnds), null);

    /// <summary>Hodor in the given state; with <paramref name="floyd"/>, Floyd works in the building and his house is empty.</summary>
    private static ColonyView View(PresenceView hodor, bool floyd) => ColonyView.Empty with
    {
        ModelVersion = 1,
        Features = [Alpha],
        Agents =
        [
            new AgentView("Hodor", "house:hodor", null) { Presence = [hodor] },
            .. floyd ? [new AgentView("Floyd", "house:floyd", null) { Presence = [new PresenceView("working", "welding", Site, true, null, null)] }] : Array.Empty<AgentView>(),
        ],
        PresenceAt = WalkEnds,
    };

    private static byte[] Render(ColonyView view) => SceneImage.Png(SceneBuilder.Build(view));

    internal static readonly Dictionary<string, Func<byte[]>> Images = new()
    {
        ["sleeping-one"] = () => Render(View(Asleep, floyd: true)),
        ["sleeping-arrival-walking"] = () => Render(View(AtTheDoor, floyd: false)),
        ["sleeping-arrival-inside"] = () => Render(View(Asleep, floyd: false)),
    };

    [Fact]
    public void One_sleeper_inside_its_house_beside_an_empty_house_matches_the_approved_golden() => Compare("sleeping-one");

    [Fact(Skip = "012 T093: the roof number (FR-024); awaiting approval of Golden/candidates/sleeping-arrival-walking.png")]
    public void A_figure_at_the_door_at_the_end_of_its_walk_home_matches_the_approved_golden() => Compare("sleeping-arrival-walking");

    [Fact(Skip = "012 T093: the roof number (FR-024); awaiting approval of Golden/candidates/sleeping-arrival-inside.png")]
    public void The_same_agent_asleep_inside_matches_the_approved_golden() => Compare("sleeping-arrival-inside");

    private static void Compare(string name) => GoldenTests.CompareWithGolden(name, Images[name]());

    [Fact]
    public void The_renders_repeat_and_the_figure_at_the_door_differs_from_the_sleeper_inside()
    {
        foreach (var render in Images.Values)
        {
            Assert.Equal(render(), render());
        }

        Assert.NotEqual(Images["sleeping-arrival-walking"](), Images["sleeping-arrival-inside"]());
    }
}
