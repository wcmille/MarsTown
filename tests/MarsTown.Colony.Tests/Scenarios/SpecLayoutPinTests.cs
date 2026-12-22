using MarsTown.Colony.Permissions;
using MarsTown.Colony.Sources;
using MarsTown.Colony.Tests.Harness;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>
/// Pins where the colony looks for specs (<c>specs/</c>, <c>specs/&lt;id&gt;/spec.md</c>, <c>plan.md</c>, <c>tasks.md</c>):
/// a missing specs folder, a <c>specs</c> file, and spec folders with odd names.
/// </summary>
public sealed class SpecLayoutPinTests : IDisposable
{
    private const string OddId = "010-two words.v2";
    private readonly ColonyFixture fixture = new(git: true);

    public void Dispose() => fixture.Dispose();

    private string SpecPath(string id) => Path.Combine(fixture.Folder, "specs", id, "spec.md");

    [Fact]
    public void Opening_for_the_game_a_folder_without_specs_throws_naming_it_and_syncs_nothing()
    {
        var clock = new TestClock();
        var store = new FakeStore(clock) { State = StoreState.Available };

        var error = Assert.Throws<NoSpecsException>(() => ColonyOpener.Open(fixture.Folder, store, store, clock));

        Assert.Equal(fixture.Folder, error.Folder);
        Assert.Equal($"no specs/ directory found in {fixture.Folder}", error.Message);
        Assert.Empty(store.Reports);
    }

    [Fact]
    public void A_specs_file_rather_than_a_folder_counts_as_no_specs()
    {
        fixture.WriteFile("specs", "not a folder\n");

        Assert.Empty(SpecReader.ReadAll(fixture.Folder));
        Assert.Throws<NoSpecsException>(() => ColonyOpener.Open(fixture.Folder, store: null));
        Assert.Null(GameStatusSync.Run(fixture.Folder, new TestClock()));
    }

    [Fact]
    public void Through_a_port_the_specs_test_asks_only_whether_the_specs_folder_is_a_directory()
    {
        var asked = new List<string>();

        Assert.True(SpecLayout.HasSpecs(fixture.Folder, path => { asked.Add(path); return true; }));
        Assert.False(SpecLayout.HasSpecs(fixture.Folder, _ => false));
        Assert.Equal([Path.Combine(fixture.Folder, "specs")], asked);
    }

    [Fact]
    public void Odd_spec_folder_names_are_read_with_their_files_in_ordinal_order()
    {
        fixture.WriteFile("specs/b two words/spec.md", "B\n");
        fixture.WriteFile("specs/b two words/tasks.md", "- [x] T001\n");
        fixture.WriteFile("specs/011.dots.v2/plan.md", "plan\n");
        fixture.WriteFile("specs/Zeta-\u00e9/spec.md", "Z\n");
        fixture.WriteFile("specs/loose.md", "a file, not a spec folder\n");
        Directory.CreateDirectory(Path.Combine(fixture.Folder, "specs", "empty"));

        Assert.Equal(
            [
                new SpecFolder("011.dots.v2", null, true, null),
                new SpecFolder("Zeta-\u00e9", "Z\n", false, null),
                new SpecFolder("b two words", "B\n", false, "- [x] T001\n"),
                new SpecFolder("empty", null, false, null),
            ],
            SpecReader.ReadAll(fixture.Folder));
    }

    [Fact]
    public void The_editor_writes_the_spec_of_an_odd_folder_name_found_by_its_number()
    {
        fixture.WriteFile($"specs/{OddId}/spec.md", "# A\n\n**Status**: Draft\n");

        var edit = SpecStatusEditor.SetStatus(fixture.Folder, "10", Actor.Commander, "Planned");

        Assert.Equal(new StatusEdit(OddId, null), edit);
        Assert.Equal("# A\n\n**Status**: Planned\n", File.ReadAllText(SpecPath(OddId)));
    }

    [Fact]
    public void The_editor_rejects_a_spec_folder_without_spec_md_naming_the_folder()
    {
        fixture.WriteFile($"specs/{OddId}/plan.md", "plan\n");

        var error = Assert.Throws<ActionInputException>(() => SpecStatusEditor.SetStatus(fixture.Folder, OddId, Actor.Commander, "Planned"));

        Assert.Equal($"specs/{OddId} has no spec.md", error.Message);
        Assert.False(File.Exists(SpecPath(OddId)));
    }

    [Fact]
    public void The_editor_rejects_a_spec_without_a_status_line_naming_its_file()
    {
        fixture.WriteFile($"specs/{OddId}/spec.md", "# A\n");

        var error = Assert.Throws<ActionInputException>(() => SpecStatusEditor.SetStatus(fixture.Folder, OddId, Actor.Commander, "Planned"));

        Assert.Equal($"specs/{OddId}/spec.md has no **Status**: line", error.Message);
        Assert.Equal("# A\n", File.ReadAllText(SpecPath(OddId)));
    }
}
