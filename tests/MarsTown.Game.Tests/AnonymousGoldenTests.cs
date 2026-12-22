using MarsTown.Farm.Plots;
using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>
/// 017 T024 (US6, FR-016, mockup docs/mockups/2026-12-22/Anonymous.html): the red helper at the colony center, at a
/// building, on a plot, in a crowd and hovered, beside Hodor and Picard (Scene.Tests fixture <c>anonymous.json</c>). Each
/// image is a candidate in Golden/candidates/ until Picard promotes it (optimistic image policy); its test is skipped by
/// name until then. No approved golden changes: anonymous figures are drawn only from <c>anonymous_presence</c>.
/// </summary>
public class AnonymousGoldenTests
{
    private const string Awaiting = "awaiting developer approval of the candidate image in Golden/candidates/";

    private static readonly ColonyView Fixture =
        ColonyReader.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "anonymous.json")));

    private static PresenceView Row(int index, string place, string animation = "welding", string? file = null, string? name = "general-purpose") =>
        new(animation == "welding" ? "working" : animation, animation, place, place.StartsWith("construction-site:", StringComparison.Ordinal), null, name ?? "Anonymous")
        {
            WorktreePath = $"C:/w/{index + 10:00}",
            Branch = $"b{index + 10}",
            Name = name,
            File = file,
        };

    private static Scene.Scene Build(PresenceView[] rows, FarmLayer? farm = null) =>
        SceneBuilder.Build(Fixture with { Anonymous = [.. rows] }, [], farm);

    private static FarmLayer Farm() => FarmLayers.From(FarmDeriver.Derive(FarmGoldenTests.Report(), FarmState.Fresh, new PlotRect(0, 0, 400, 400)));

    internal static readonly Dictionary<string, Func<byte[]>> Images = new()
    {
        ["anonymous-center"] = () => SceneImage.Png(Build([Row(0, "colony-center")])),
        ["anonymous-building"] = () => SceneImage.Png(Build([Row(0, "construction-site:004-map-ui-shell", name: "explore")])),
        ["anonymous-plot"] = () => SceneImage.Png(Build([Row(0, "farm", file: "src/Store/ColonyStore.cs"), Row(1, "farm", file: "src/New.cs", name: null)], Farm())),
        ["anonymous-crowd"] = () => SceneImage.Png(Build([.. Enumerable.Range(0, 12).Select(i => Row(i, "colony-center", name: $"helper-{i:00}"))])),
        ["anonymous-hover"] = () => SceneImage.Png(Build([Row(0, "colony-center")]).WithHover("anon:general-purpose:0")),
    };

    private static void Compare(string name) => GoldenTests.CompareWithGolden(name, Images[name]());

    [Fact(Skip = Awaiting)]
    public void A_helper_at_the_colony_center_matches_the_approved_golden() => Compare("anonymous-center");

    [Fact(Skip = Awaiting)]
    public void A_helper_at_its_features_building_matches_the_approved_golden() => Compare("anonymous-building");

    [Fact(Skip = Awaiting)]
    public void Helpers_on_a_plot_and_at_the_farms_spot_match_the_approved_golden() => Compare("anonymous-plot");

    [Fact(Skip = Awaiting)]
    public void Twelve_helpers_at_the_colony_center_match_the_approved_golden() => Compare("anonymous-crowd");

    [Fact(Skip = Awaiting)]
    public void A_hovered_helper_matches_the_approved_golden() => Compare("anonymous-hover");

    [Fact]
    public void Each_render_repeats_byte_for_byte()
    {
        foreach (var (name, render) in Images)
        {
            Assert.True(render().AsSpan().SequenceEqual(render()), name + " differs between two renders");
        }
    }

    [Fact]
    public void Every_candidate_on_disk_is_the_current_render()
    {
        foreach (var (name, render) in Images)
        {
            var candidate = Path.Combine(AppContext.BaseDirectory, "Golden", "candidates", name + ".png");
            Assert.True(File.Exists(candidate), name + " has no candidate");
            Assert.True(File.ReadAllBytes(candidate).AsSpan().SequenceEqual(render()), name + " candidate is not the current render");
        }
    }
}
