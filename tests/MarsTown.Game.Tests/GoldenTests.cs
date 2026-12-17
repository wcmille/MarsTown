using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>
/// Golden images (SC-001, FR-014). A golden test compares the render with an approved image in Golden/.
/// Images the developer has not approved yet are in Golden/candidates/ and their golden tests are skipped
/// until the image is approved and moved up into Golden/.
/// </summary>
public class GoldenTests
{
    /// <summary>Why a golden test is skipped while its image is redrawn for the new layout (data core first in the house row).</summary>
    internal const string LayoutMoved = "layout moved (docs/style-guide/map.md, Growth directions: the data core stands first in the house row); the old approved image is kept and the new render awaits approval in Golden/candidates/";

    internal const string AwaitingApproval = "awaiting developer approval of the candidate image in Golden/candidates/";

    /// <summary>Why a golden test is skipped while its image is redrawn with labels on hover only and the colony center drawn (004 amendment 2026-12-16, D6).</summary>
    internal const string HoverLabels = "labels show on hover only, the colony center is drawn and the first building row moved to ty 8 (004 FR-020, FR-024, FR-028, T081); the old approved image is kept and the new render awaits approval in Golden/candidates/";

    [Fact(Skip = GoldenTests.AwaitingApproval + "three-specs.png")]
    public void Three_specs_match_the_approved_golden() => AssertGolden("three-specs");

    [Fact(Skip = GoldenTests.AwaitingApproval + "tentative.png")]
    public void Tentative_floors_match_the_approved_golden() => AssertGolden("tentative");

    [Fact(Skip = GoldenTests.AwaitingApproval + "progress.png")]
    public void Progress_at_none_some_all_and_forty_tasks_matches_the_approved_golden() => AssertGolden("progress");

    [Fact(Skip = GoldenTests.AwaitingApproval + "cutaway.png")]
    public void An_agent_inside_a_building_with_its_cutaway_matches_the_approved_golden() => AssertGolden("cutaway");

    [Fact]
    public void An_empty_colony_matches_the_approved_golden() => AssertGolden("empty");

    [Fact(Skip = GoldenTests.AwaitingApproval + "stale.png")]
    public void Stale_and_unreadable_marks_match_the_approved_golden() => AssertGolden("stale");

    [Fact]
    public void Rendering_the_same_colony_twice_through_the_command_gives_identical_pngs()
    {
        var first = RenderThroughCommand("three-specs.json");
        var second = RenderThroughCommand("three-specs.json");

        Assert.Equal(first, second);
    }

    [Fact]
    public void The_render_command_draws_the_scene_at_1280_by_720()
    {
        var image = PngTestReader.Decode(RenderThroughCommand("three-specs.json"));

        Assert.Equal((SceneBuilder.Width, SceneBuilder.Height), (image.Width, image.Height));
        Assert.Equal(Rgb(Palette.Background), image.Pixel(2, 2));
        var lid = Layout.Project(Layout.DataCoreTile.X, Layout.DataCoreTile.Y);
        Assert.Equal(Rgb(Palette.CoreLid), image.Pixel(lid.X - 12, lid.Y + 16 - 8 - 30));
    }

    [Fact]
    public void The_render_command_reports_a_missing_colony_file_and_exits_2()
    {
        var output = Path.Combine(Path.GetTempPath(), $"marstown-{Guid.NewGuid():N}.png");
        var error = new StringWriter();

        var exit = Program.Run(["--render", "no-such-colony.json", output], error);

        Assert.Equal(2, exit);
        Assert.StartsWith("marstown-game: cannot read no-such-colony.json", error.ToString(), StringComparison.Ordinal);
        Assert.False(File.Exists(output));
    }

    [Fact(Skip = GoldenTests.AwaitingApproval + "ticker.png")]
    public void The_ticker_with_history_events_matches_the_approved_golden()
    {
        var actual = RenderThroughCommand("three-specs.json", "events.json");
        CompareWithGolden("ticker", actual);
    }

    [Fact(Skip = GoldenTests.AwaitingApproval + "sample-sheet.png")]
    public void Us6_sc3_the_sample_sheet_matches_the_approved_golden()
    {
        var output = Path.Combine(Path.GetTempPath(), $"marstown-{Guid.NewGuid():N}.png");
        try
        {
            Assert.Equal(0, Program.Run(["--render-sheet", output], TextWriter.Null));
            CompareWithGolden("sample-sheet", File.ReadAllBytes(output));
        }
        finally
        {
            File.Delete(output);
        }
    }

    [Fact]
    public void The_render_sheet_command_writes_the_sheet_of_every_kind_of_the_model()
    {
        var output = Path.Combine(Path.GetTempPath(), $"marstown-{Guid.NewGuid():N}.png");
        try
        {
            Assert.Equal(0, Program.Run(["--render-sheet", output], TextWriter.Null));
            var expected = SceneImage.Png(SampleSheet.Build(MarsTown.Colony.Registry.ObjectKinds.All));
            Assert.Equal(expected, File.ReadAllBytes(output));
        }
        finally
        {
            File.Delete(output);
        }
    }

    [Fact]
    public void Events_given_to_the_render_command_change_the_image()
    {
        Assert.NotEqual(RenderThroughCommand("three-specs.json"), RenderThroughCommand("three-specs.json", "events.json"));
    }

    [Fact]
    public void The_render_command_reports_a_missing_events_file_and_exits_2()
    {
        var output = Path.Combine(Path.GetTempPath(), $"marstown-{Guid.NewGuid():N}.png");
        var error = new StringWriter();

        var exit = Program.Run(["--render", Path.Combine(AppContext.BaseDirectory, "Fixtures", "three-specs.json"), "--events", "no-such-events.json", output], error);

        Assert.Equal(2, exit);
        Assert.StartsWith("marstown-game: cannot read no-such-events.json", error.ToString(), StringComparison.Ordinal);
        Assert.False(File.Exists(output));
    }

    [Fact(Skip = GoldenTests.AwaitingApproval + "hover-building.png")]
    public void Us9_sc2_a_hovered_building_matches_the_approved_golden() => CompareWithGolden("hover-building", RenderWith("three-specs.json", "--hover", "building:001-alpha"));

    [Fact]
    public void A_hovered_house_matches_the_approved_golden() => CompareWithGolden("hover-house", RenderWith("agents.json", "--hover", "house:hodor"));

    [Fact(Skip = GoldenTests.AwaitingApproval + "hover-agent.png")]
    public void A_hovered_figure_matches_the_approved_golden() => CompareWithGolden("hover-agent", RenderWith("presence.json", "--hover", "agent:hodor"));

    [Fact(Skip = GoldenTests.AwaitingApproval + "hover-data-core.png")]
    public void The_hovered_data_core_matches_the_approved_golden() => CompareWithGolden("hover-data-core", RenderWith("three-specs.json", "--hover", "data-core"));

    [Fact(Skip = GoldenTests.AwaitingApproval + "hover-farm.png")]
    public void Us9_sc3_the_hovered_farm_matches_the_approved_golden() => CompareWithGolden("hover-farm", SceneImage.Png(FarmGoldenTests.Build().WithHover("farm")));

    [Fact(Skip = GoldenTests.AwaitingApproval + "hover-colony-center.png")]
    public void Us10_sc3_the_hovered_colony_center_matches_the_approved_golden() => CompareWithGolden("hover-colony-center", RenderWith("presence.json", "--hover", "colony-center"));

    [Fact(Skip = GoldenTests.AwaitingApproval + "hover-overlap.png")]
    public void Us9_sc4_a_hovered_figure_in_front_of_a_building_matches_the_approved_golden() => CompareWithGolden("hover-overlap", RenderWith("cutaway.json", "--hover", "agent:hodor"));

    [Theory]
    [InlineData("800x600", Skip = GoldenTests.AwaitingApproval + "size-800x600.png")]
    [InlineData("1920x1080", Skip = GoldenTests.AwaitingApproval + "size-1920x1080.png")]
    [InlineData("3440x1440", Skip = GoldenTests.AwaitingApproval + "size-3440x1440.png")]
    [InlineData("1080x1920", Skip = GoldenTests.AwaitingApproval + "size-1080x1920.png")]
    public void Us11_sc4_a_window_size_matches_the_approved_golden(string size) =>
        CompareWithGolden("size-" + size, RenderWith("three-specs.json", "--events", Path.Combine(AppContext.BaseDirectory, "Fixtures", "events.json"), "--size", size));

    /// <summary>The render command on a fixture with extra options.</summary>
    internal static byte[] RenderWith(string fixture, params string[] options)
    {
        var output = Path.Combine(Path.GetTempPath(), $"marstown-{Guid.NewGuid():N}.png");
        try
        {
            Assert.Equal(0, Program.Run(["--render", Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture), .. options, output], TextWriter.Null));
            return File.ReadAllBytes(output);
        }
        finally
        {
            File.Delete(output);
        }
    }

    internal static byte[] RenderThroughCommand(string fixture, string? events = null)
    {
        var output = Path.Combine(Path.GetTempPath(), $"marstown-{Guid.NewGuid():N}.png");
        try
        {
            string[] args = events is null
                ? ["--render", Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture), output]
                : ["--render", Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture), "--events", Path.Combine(AppContext.BaseDirectory, "Fixtures", events), output];
            var exit = Program.Run(args, TextWriter.Null);
            Assert.Equal(0, exit);
            return File.ReadAllBytes(output);
        }
        finally
        {
            File.Delete(output);
        }
    }

    internal static void AssertGolden(string name) => CompareWithGolden(name, RenderThroughCommand(name + ".json"));

    internal static void CompareWithGolden(string name, byte[] actual)
    {
        var golden = Path.Combine(AppContext.BaseDirectory, "Golden", name + ".png");
        if (!File.Exists(golden) || !File.ReadAllBytes(golden).AsSpan().SequenceEqual(actual))
        {
            var actualPath = Path.Combine(AppContext.BaseDirectory, name + ".actual.png");
            File.WriteAllBytes(actualPath, actual);
            Assert.Fail($"{name}.png differs from its approved golden (or none is approved); the render is at {actualPath}");
        }
    }

    private static (byte, byte, byte, byte) Rgb(Rgba c) => (c.R, c.G, c.B, 255);
}
