using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests;

/// <summary>T025 (SC-002, FR-009, research R5): the panel confirms before it changes anything.</summary>
public sealed class DeskPanelSessionTests : IDisposable
{
    private readonly DeskFixture fixture = new();
    private readonly string spec;

    public DeskPanelSessionTests() => spec = fixture.WriteSpec("004-map", "Draft");

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void The_action_is_called_unconfirmed_first_and_confirmed_only_after_Accept()
    {
        var calls = new List<bool>();
        var desk = fixture.Actions();
        var session = new DeskPanelSession();
        DeskResult Mark(bool confirmed)
        {
            calls.Add(confirmed);
            return desk.MarkPlanned(DeskActor.Commander, "004-map", confirmed);
        }

        var first = session.Request(Mark);

        Assert.Equal(DeskResult.NeedsConfirmation, first.Status);
        Assert.Equal(first.Reason, session.Pending);
        Assert.Equal([false], calls);
        Assert.Equal(spec, File.ReadAllText(fixture.SpecPath("004-map")));

        var done = session.Accept();

        Assert.Equal(DeskResult.Done, done!.Status);
        Assert.Equal([false, true], calls);
        Assert.Null(session.Pending);
        Assert.Contains("**Status**: Planned", File.ReadAllText(fixture.SpecPath("004-map")), StringComparison.Ordinal);
    }

    [Fact]
    public void Cancel_changes_nothing_and_a_later_Accept_does_nothing()
    {
        var session = new DeskPanelSession();
        var desk = fixture.Actions();

        session.Request(c => desk.MarkPlanned(DeskActor.Commander, "004-map", c));
        session.Cancel();

        Assert.Null(session.Pending);
        Assert.Null(session.Accept());
        Assert.Equal(spec, File.ReadAllText(fixture.SpecPath("004-map")));
        Assert.Empty(fixture.Events());
    }

    [Fact]
    public void An_action_that_needs_no_confirmation_runs_once_unconfirmed()
    {
        var calls = new List<bool>();
        var session = new DeskPanelSession();
        var desk = fixture.Actions();

        var result = session.Request(c =>
        {
            calls.Add(c);
            return desk.AskQuestion(DeskActor.Commander, "a note to self");
        });

        Assert.Equal(DeskResult.Done, result.Status);
        Assert.Equal([false], calls);
        Assert.Null(session.Pending);
    }

    [Fact]
    public void A_refusal_is_never_asked_to_confirm()
    {
        var session = new DeskPanelSession();
        var desk = fixture.Actions();

        var result = session.Request(c => desk.MarkPlanned(DeskActor.Agent("Hodor"), "004-map", c));

        Assert.Equal(DeskResult.Refused, result.Status);
        Assert.Null(session.Pending);
    }
}
