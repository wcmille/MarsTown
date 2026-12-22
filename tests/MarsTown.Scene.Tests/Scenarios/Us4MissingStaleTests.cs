namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Spec 004 User Story 4: missing and stale data are not errors (FR-008, FR-009, FR-016).</summary>
public sealed class Us4MissingStaleTests : IDisposable
{
    private static readonly FeatureView Synced = new("001-a", 1, "A", "Planned", true, "solid", 1, 1, false, 0.5);
    private static readonly FeatureView OutOfStep = new("002-b", 2, "B", "Planned", false, "solid", 1, 1, false, 0.5);
    private readonly string folder = Path.Combine(Path.GetTempPath(), "marstown-us4-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Sc1_an_empty_colony_shows_only_the_data_core_and_says_the_colony_is_empty()
    {
        var scene = SceneBuilder.Build(ColonyReader.Read("""{ "model_version": 1, "features": [], "agents": [] }"""));

        var kinds = scene.Primitives.Select(p => p.Kind).Distinct().Order().ToList();
        Assert.Equal(["background", "banner", "colony-center", "data-core", "ground", "ticker"], kinds);
        Assert.Contains(scene.Primitives.OfType<TextPrimitive>(), t => t.Kind == "ticker" && t.Text == "The colony is empty.");
        Assert.Equal("The colony is empty.", scene.Banner);
        Assert.Contains(scene.Primitives.OfType<TextPrimitive>(), t => t.Kind == "banner" && t.Text == "The colony is empty.");
    }

    [Fact]
    public void A_colony_from_a_newer_model_shows_the_refusal_as_its_banner()
    {
        var scene = SceneBuilder.Build(ColonyReader.Read("""{ "model_version": 9 }"""));

        Assert.StartsWith("This colony was written by a newer MarsTown", scene.Banner, StringComparison.Ordinal);
    }

    [Fact]
    public void A_colony_with_features_has_no_banner()
    {
        Assert.Null(SceneBuilder.Build(ColonyView.Empty with { Features = [Synced] }).Banner);
    }

    [Fact]
    public void Sc2_a_feature_out_of_step_gets_a_hatched_stale_mark_and_the_word_STALE()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty with { Features = [Synced, OutOfStep] });

        AssertStale(scene, "building:002-b");
        Assert.DoesNotContain(scene.Primitives, p => p.ObjectId == "building:001-a" && p.Part.StartsWith("stale", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("spec-file-missing")]
    [InlineData("status-out-of-step")]
    public void Sc2_a_feature_named_by_a_staleness_warning_is_stale(string code)
    {
        var view = ColonyView.Empty with { Features = [Synced], Warnings = [new WarningView(code, "001-a", "...")] };

        AssertStale(SceneBuilder.Build(view), "building:001-a");
    }

    [Theory]
    [InlineData("store-missing")]
    [InlineData("store-unreadable")]
    public void Sc2_without_a_readable_store_every_house_is_marked_stale(string code)
    {
        var view = ColonyView.Empty with
        {
            Agents = [new AgentView("Hodor", "house:hodor", null), new AgentView("Floyd", "house:floyd", null)],
            Warnings = [new WarningView(code, "store", "...")],
        };

        var scene = SceneBuilder.Build(view);

        AssertStale(scene, "house:hodor");
        AssertStale(scene, "house:floyd");
    }

    [Fact]
    public void An_agent_file_without_a_name_marks_that_agents_own_house_unreadable_and_draws_no_second_house()
    {
        // 003 names such an agent from its file name (broken.md is Broken, house:broken) and warns agent-name-missing.
        var view = ColonyView.Empty with
        {
            Agents = [new AgentView("Hodor", "house:hodor", null), new AgentView("Broken", "house:broken", null)],
            Warnings = [new WarningView("agent-name-missing", ".claude/agents/broken.md", "no name")],
        };

        var scene = SceneBuilder.Build(view);

        const string id = "house:broken";
        Assert.Equal(["house:hodor", "house:broken"], scene.Primitives.Where(p => p.Kind == "house").Select(p => p.ObjectId).Distinct());
        var walls = scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.ObjectId == id && p.Part == "wall").ToList();
        Assert.NotEmpty(walls);
        Assert.All(walls, w => Assert.True(w.Dashed && w.Fill == Fill.Outline));
        Assert.Contains(scene.Primitives.OfType<TextPrimitive>(), t => t.ObjectId == id && t.Text == "?");
        Assert.Contains(scene.WithHover(id).Primitives.OfType<TextPrimitive>(), t => t.ObjectId == id && t.Part == "label" && t.Text == "unreadable");
        Assert.DoesNotContain(scene.Primitives.OfType<PolygonPrimitive>(), p => p.ObjectId == "house:hodor" && p.Dashed);
    }

    [Fact]
    public void An_agent_name_warning_that_matches_no_house_draws_no_house()
    {
        var view = ColonyView.Empty with
        {
            Agents = [new AgentView("Hodor", "house:hodor", null)],
            Warnings = [new WarningView("agent-name-missing", ".claude/agents/broken.md", "no name")],
        };

        Assert.Equal(["house:hodor"], SceneBuilder.Build(view).Primitives.Where(p => p.Kind == "house").Select(p => p.ObjectId).Distinct());
    }

    [Fact]
    public void Outside_a_git_repository_the_houses_are_not_marked_stale()
    {
        var view = ColonyView.Empty with
        {
            Agents = [new AgentView("Hodor", "house:hodor", null)],
            Warnings = [new WarningView("not-a-git-repository", "git", "not a git repository")],
        };

        Assert.DoesNotContain(SceneBuilder.Build(view).Primitives, p => p.Part.StartsWith("stale", StringComparison.Ordinal));
    }

    [Fact]
    public void Sc3_a_folder_without_specs_is_named_plainly_and_left_unchanged()
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "readme.txt"), "x");
        var before = Listing();

        var message = FolderCheck.Check(folder);

        Assert.Equal("This is not a project folder MarsTown can show: no specs directory found.", message);
        Assert.Equal(before, Listing());
    }

    [Fact]
    public void A_folder_with_a_specs_directory_can_be_shown()
    {
        Directory.CreateDirectory(Path.Combine(folder, "specs"));
        var before = Listing();

        Assert.Null(FolderCheck.Check(folder));
        Assert.Equal(before, Listing());
    }

    [Fact]
    public void A_folder_that_does_not_exist_is_not_a_project_folder_and_is_not_created()
    {
        Assert.Equal("This is not a project folder MarsTown can show: no specs directory found.", FolderCheck.Check(folder));
        Assert.False(Directory.Exists(folder));
    }

    [Fact]
    public void A_specs_file_is_not_a_specs_directory()
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "specs"), "not a folder");

        Assert.Equal(FolderCheck.NotAProjectFolder, FolderCheck.Check(folder));
    }

    [Fact]
    public void Given_the_layout_s_answer_the_check_asks_it_about_the_folder_and_touches_no_disk()
    {
        var asked = new List<string>();

        Assert.Null(FolderCheck.Check(folder, f => { asked.Add(f); return true; }));
        Assert.Equal(FolderCheck.NotAProjectFolder, FolderCheck.Check(folder, _ => false));
        Assert.Equal([folder], asked);
        Assert.False(Directory.Exists(folder));
    }

    private static void AssertStale(Scene scene, string objectId)
    {
        Assert.Contains(scene.Primitives.OfType<PolygonPrimitive>(), p => p.ObjectId == objectId && p.Part == "stale_mark" && p.Fill == Fill.Hatch);
        Assert.Contains(scene.Primitives.OfType<TextPrimitive>(), t => t.ObjectId == objectId && t.Part == "stale_text" && t.Text == "STALE");
    }

    private List<string> Listing() =>
        [.. Directory.EnumerateFileSystemEntries(folder, "*", SearchOption.AllDirectories).Select(p => p + "|" + File.GetLastWriteTimeUtc(p).Ticks).Order()];
}
