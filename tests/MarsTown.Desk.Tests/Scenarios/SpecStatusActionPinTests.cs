using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests.Scenarios;

/// <summary>
/// Pins what Mark Planned and Back to Draft answer before either changes a spec, word for word, so the two actions can
/// share their steps: a missing spec, a spec with no status line, a spec already at the target, and the question asked
/// before confirmation.
/// </summary>
public sealed class SpecStatusActionPinTests : IDisposable
{
    private readonly DeskFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    private DeskResult Act(string action, string feature, bool confirmed) => action == "planned"
        ? fixture.Actions().MarkPlanned(DeskActor.Commander, feature, confirmed)
        : fixture.Actions().BackToDraft(DeskActor.Commander, feature, confirmed);

    [Theory]
    [InlineData("planned")]
    [InlineData("draft")]
    public void A_missing_spec_is_rejected_with_the_same_words_by_both_actions(string action)
    {
        var result = Act(action, "007", confirmed: true);

        Assert.Equal(DeskResult.Rejected, result.Status);
        Assert.Equal("spec 007 does not exist", result.Reason);
        Assert.Equal("Commander", result.Source);
        Assert.Equal("Commander could not act: spec 007 does not exist", result.Ticker);
        Assert.Empty(fixture.Events());
    }

    [Theory]
    [InlineData("planned")]
    [InlineData("draft")]
    public void A_spec_with_no_status_line_is_rejected_by_both_actions_and_named_by_its_folder(string action)
    {
        var text = fixture.WriteSpec("007-pins", null);

        var result = Act(action, "7", confirmed: true);

        Assert.Equal(DeskResult.Rejected, result.Status);
        Assert.Equal("specs/007-pins/spec.md has no **Status**: line", result.Reason);
        Assert.Equal("Commander could not act: specs/007-pins/spec.md has no **Status**: line", result.Ticker);
        Assert.Equal(text, File.ReadAllText(fixture.SpecPath("007-pins")));
        Assert.Empty(fixture.Events());
    }

    [Theory]
    [InlineData("planned")]
    [InlineData("draft")]
    public void A_spec_folder_without_spec_md_is_rejected_as_having_no_status_line(string action)
    {
        Directory.CreateDirectory(Path.Combine(fixture.Folder, "specs", "007-pins"));

        var result = Act(action, "7", confirmed: true);

        Assert.Equal(DeskResult.Rejected, result.Status);
        Assert.Equal("specs/007-pins/spec.md has no **Status**: line", result.Reason);
        Assert.False(File.Exists(fixture.SpecPath("007-pins")));
        Assert.Empty(fixture.Events());
    }

    [Theory]
    [InlineData("planned", "Planned (2026-12-15)", "008-two words.v2 is already Planned")]
    [InlineData("draft", "Draft", "008-two words.v2 is already Draft")]
    public void A_spec_with_an_odd_folder_name_is_read_by_its_number(string action, string status, string reason)
    {
        fixture.WriteSpec("008-two words.v2", status);

        var result = Act(action, "8", confirmed: false);

        Assert.Equal((DeskResult.Unchanged, reason), (result.Status, result.Reason));
    }

    [Theory]
    [InlineData("planned", "Planned (2026-12-15)", "007-pins is already Planned", "007-pins was already Planned")]
    [InlineData("draft", "Draft", "007-pins is already Draft", "007-pins was already Draft")]
    public void A_spec_already_at_the_target_is_unchanged_by_its_number(string action, string status, string reason, string ticker)
    {
        var text = fixture.WriteSpec("007-pins", status);

        var result = Act(action, "007", confirmed: false);

        Assert.Equal(DeskResult.Unchanged, result.Status);
        Assert.Equal(reason, result.Reason);
        Assert.Equal("Commander", result.Source);
        Assert.Equal(ticker, result.Ticker);
        Assert.Equal(text, File.ReadAllText(fixture.SpecPath("007-pins")));
        Assert.Empty(fixture.Events());
    }

    [Theory]
    [InlineData("planned", "Draft", "mark 007-pins Planned? Its status line changes to Planned; Picard commits it.")]
    [InlineData("draft", "Planned (2026-12-15)", "move 007-pins back to Draft? Its status line changes to Draft; Picard commits it.")]
    public void Before_confirmation_each_action_asks_its_own_question_about_the_folder(string action, string status, string question)
    {
        var text = fixture.WriteSpec("007-pins", status);

        var result = Act(action, "7", confirmed: false);

        Assert.Equal(DeskResult.NeedsConfirmation, result.Status);
        Assert.Equal(question, result.Reason);
        Assert.Equal("Commander", result.Source);
        Assert.Equal(string.Empty, result.Ticker);
        Assert.Equal(text, File.ReadAllText(fixture.SpecPath("007-pins")));
        Assert.Empty(fixture.Events());
    }
}
