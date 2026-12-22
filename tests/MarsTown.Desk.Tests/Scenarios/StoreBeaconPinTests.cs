using System.Text.Json.Nodes;
using MarsTown.Desk.Beacons;
using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests.Scenarios;

/// <summary>
/// Pins what the question and merge beacons list from the store, so the code they share can be written once: the
/// items when the store can be read, the event id as the ref, and no items when the store is missing or unreadable.
/// </summary>
public sealed class StoreBeaconPinTests : IDisposable
{
    private readonly DeskFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    private DeskContext Context() => DeskContext.Open(fixture.Folder, fixture.Store);

    [Fact]
    public void Questions_list_each_open_question_with_its_event_id_as_ref_and_the_text_whole()
    {
        var longText = new string('q', 90);
        var first = fixture.Question("Hodor", "which of A\nor B?");
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        var second = fixture.Question("Floyd", longText);

        var items = new QuestionBeacon().List(Context());

        Assert.Equal(
            [
                new BeaconItem(first.ToString(System.Globalization.CultureInfo.InvariantCulture), "which of A or B?", "Hodor", "2026-12-16T10:00:00.000Z", false, "which of A\nor B?"),
                new BeaconItem(second.ToString(System.Globalization.CultureInfo.InvariantCulture), new string('q', 77) + "...", "Floyd", "2026-12-16T10:01:00.000Z", false, longText),
            ],
            items);
    }

    [Fact]
    public void Merges_list_each_pending_request_with_the_branch_as_subject_and_the_deferred_mark()
    {
        var plain = fixture.MergeRequest("hodor/001-a");
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        var withMessage = fixture.Report(new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "agent",
            ["agent"] = "Floyd",
            ["kind"] = "decision_request",
            ["message"] = "merge the map please",
            ["detail"] = new JsonObject { ["subject_kind"] = "merge", ["subject"] = "floyd/002-b" },
        });
        Assert.Equal(DeskResult.Done, fixture.Actions().DeferMerge(DeskActor.Commander, withMessage, null, confirmed: true).Status);

        var items = new MergeBeacon().List(Context());

        Assert.Equal(
            [
                new BeaconItem(plain.ToString(System.Globalization.CultureInfo.InvariantCulture), "hodor/001-a", "Picard", "2026-12-16T10:00:00.000Z", false, "hodor/001-a"),
                new BeaconItem(withMessage.ToString(System.Globalization.CultureInfo.InvariantCulture), "floyd/002-b", "Floyd", "2026-12-16T10:01:00.000Z", true, "merge the map please"),
            ],
            items);
    }

    [Fact]
    public void Without_a_store_neither_kind_lists_anything()
    {
        var context = DeskContext.Open(fixture.Folder, null);

        Assert.Empty(new QuestionBeacon().List(context));
        Assert.Empty(new MergeBeacon().List(context));
    }

    [Fact]
    public void A_store_file_that_cannot_be_read_lists_nothing_for_either_kind()
    {
        fixture.Question("Hodor", "which of A or B?");
        fixture.MergeRequest("hodor/001-a");
        File.WriteAllText(fixture.Store.Repository.DatabasePath, "not a database, just text that is long enough to be read as a header by sqlite");
        foreach (var suffix in new[] { "-wal", "-shm" })
        {
            File.Delete(fixture.Store.Repository.DatabasePath + suffix);
        }

        var context = Context();

        Assert.Equal(MarsTown.Colony.Sources.StoreState.Unreadable, context.StoreState);
        Assert.Empty(new QuestionBeacon().List(context));
        Assert.Empty(new MergeBeacon().List(context));
    }

    [Fact]
    public void A_null_context_is_refused_by_both_kinds()
    {
        Assert.Throws<ArgumentNullException>(() => new QuestionBeacon().List(null!));
        Assert.Throws<ArgumentNullException>(() => new MergeBeacon().List(null!));
    }
}
