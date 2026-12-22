using MarsTown.Scene;
using MarsTown.Scene.Menu;

namespace MarsTown.Game.Tests;

/// <summary>
/// 015 T014 (FR-009, D5, mockup docs/mockups/2026-12-21/Sound.html): the sound control at the right end of the text log,
/// as the window draws it with the menu button and the rotate buttons. Each image is a candidate in Golden/candidates/
/// until Picard promotes it (optimistic image policy); its test is skipped by name until then. No approved golden
/// changes: the control is drawn only when <see cref="SceneOptions.Sound"/> is set.
/// </summary>
public class SoundGoldenTests
{
    private const string Awaiting = "awaiting developer approval of the candidate image in Golden/candidates/";

    private static readonly TickerLine[] Lines =
    [
        new("Hodor", "2026-12-21T10:00:00Z", "Hodor started work on feature 015-sound-effects", false),
        new("MarsTown", "2026-12-21T10:05:00Z", "Sol 4 test run: 2 red, 30 green recorded, and a line long enough to be cut before the sound control at the right", false),
    ];

    private static Scene.Scene Build(SoundControlState sound) =>
        SceneBuilder.Build(
            ColonyReader.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "three-specs.json"))),
            Lines,
            null,
            Scene.Sprites.EmptySpriteSet.Instance,
            SceneSize.Default,
            new SceneOptions { ProjectMenu = MenuState.Closed(@"C:\GitProjects"), RotateButtons = true, Sound = sound });

    private static byte[] Png(Scene.Scene scene)
    {
        var camera = Camera.Default.Resize(new Bounds(0, 0, SceneBuilder.Width, SceneBuilder.Height - SceneBuilder.TickerStripHeight), scene.MapArea);
        return SceneImage.Png(scene, camera);
    }

    internal static readonly Dictionary<string, Func<byte[]>> Images = new()
    {
        ["sound-off"] = () => Png(Build(new SoundControlState(true, 50))),
        ["sound-on"] = () => Png(Build(new SoundControlState(false, 70))),
        ["sound-hover"] = () =>
        {
            var state = new SoundControlState(false, 100);
            var scene = Build(state);
            return Png(scene with { Primitives = [.. scene.Primitives, .. SoundControl.Draw(state, SceneSize.Default, hover: true)] });
        },
    };

    private static void Compare(string name) => GoldenTests.CompareWithGolden(name, Images[name]());

    [Fact(Skip = Awaiting)]
    public void The_muted_control_matches_the_approved_golden() => Compare("sound-off");

    [Fact(Skip = Awaiting)]
    public void The_control_on_at_70_percent_matches_the_approved_golden() => Compare("sound-on");

    [Fact(Skip = Awaiting)]
    public void The_hovered_control_at_100_percent_matches_the_approved_golden() => Compare("sound-hover");

    [Fact]
    public void Each_render_repeats_byte_for_byte()
    {
        foreach (var (name, render) in Images)
        {
            Assert.True(render().AsSpan().SequenceEqual(render()), name + " differs between two renders");
        }
    }
}
