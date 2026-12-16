using System.Security.Cryptography;
using System.Text.Json.Nodes;
using MarsTown.Desk.Beacons;
using MarsTown.Desk.Tests.Harness;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Desk.Tests.Scenarios;

/// <summary>T011, US1: see what is waiting on me (FR-001, FR-002, FR-010, edge cases).</summary>
public sealed class Us1BeaconTests : IDisposable
{
    private readonly DeskFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    private string DeskText() => DeskView.Write(DeskBeacons.Default(), DeskContext.Open(fixture.Folder, fixture.Store));

    private JsonNode Desk() => JsonNode.Parse(DeskText())!["desk"]!;

    private static JsonNode Beacon(JsonNode desk, string kind) =>
        desk["beacons"]!.AsArray().Single(b => (string)b!["kind"]! == kind)!;

    [Fact]
    public void Sc1_two_Draft_specs_one_question_and_one_merge_request_give_counts_2_1_1()
    {
        fixture.WriteSpec("001-a", "Draft");
        fixture.WriteSpec("002-b", "Planned (2026-12-16)");
        fixture.WriteSpec("003-c", "Draft");
        fixture.Question("Hodor", "which of A or B?");
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        fixture.MergeRequest("hodor/002-colony-store");

        JsonAssert.Equal("""
            {"nothing_waiting":false,"notes":[],"beacons":[
              {"kind":"draft-spec","place":"data-core","label":"Draft specs awaiting Planned","count":2,"items":[
                {"ref":"001-a","subject":"001-a","raised_by":"spec file","raised_at":null,"deferred":false,"text":"Spec 001-a","note":null},
                {"ref":"003-c","subject":"003-c","raised_by":"spec file","raised_at":null,"deferred":false,"text":"Spec 003-c","note":null}]},
              {"kind":"question","place":"data-core","label":"Questions from agents","count":1,"items":[
                {"ref":"1","subject":"which of A or B?","raised_by":"Hodor","raised_at":"2026-12-16T10:00:00.000Z","deferred":false,"text":"which of A or B?","note":null}]},
              {"kind":"merge","place":"data-core","label":"Branches awaiting a merge decision","count":1,"items":[
                {"ref":"2","subject":"hodor/002-colony-store","raised_by":"Picard","raised_at":"2026-12-16T10:01:00.000Z","deferred":false,"text":"hodor/002-colony-store","note":null}]}]}
            """, Desk());
    }

    [Fact]
    public void Sc2_nothing_waiting_shows_no_beacons_and_says_so()
    {
        fixture.WriteSpec("001-a", "Planned (2026-12-16)");
        fixture.Question("Hodor", "q");
        fixture.Report(new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "commander",
            ["agent"] = "Commander",
            ["kind"] = "answer",
            ["message"] = "a",
            ["detail"] = new JsonObject { ["question_id"] = 1 },
        });

        JsonAssert.Equal("""{"nothing_waiting":true,"notes":[],"beacons":[]}""", Desk());
    }

    [Fact]
    public void Sc3_a_Draft_spec_is_raised_by_its_latest_status_event_when_the_store_has_one()
    {
        fixture.WriteSpec("001-a", "Draft");
        fixture.Report(new JsonObject
        {
            ["template_version"] = 1,
            ["actor"] = "agent",
            ["agent"] = "Scrooge",
            ["kind"] = "spec_status",
            ["feature"] = "001-a",
            ["detail"] = new JsonObject { ["status"] = "Draft" },
        });

        var item = Beacon(Desk(), "draft-spec")["items"]![0]!;

        Assert.Equal("Scrooge", (string)item["raised_by"]!);
        Assert.Equal("2026-12-16T10:00:00.000Z", (string)item["raised_at"]!);
    }

    [Fact]
    public void A_spec_with_no_status_line_is_a_Draft_item_with_a_note()
    {
        fixture.WriteSpec("001-a", null);

        var item = Beacon(Desk(), "draft-spec")["items"]![0]!;

        Assert.Equal("001-a", (string)item["ref"]!);
        Assert.Equal("no **Status**: line in spec.md; shown as Draft", (string)item["note"]!);
    }

    [Fact]
    public void A_long_question_is_shortened_in_the_list_and_full_in_its_text()
    {
        var text = "Should the sync tool " + string.Concat(Enumerable.Repeat("really ", 20)) + "\nrun every hour?";
        fixture.Question("Hodor", text);

        var item = Beacon(Desk(), "question")["items"]![0]!;

        var subject = (string)item["subject"]!;
        Assert.Equal(80, subject.Length);
        Assert.EndsWith("...", subject, StringComparison.Ordinal);
        Assert.DoesNotContain('\n', subject);
        Assert.Equal(text, (string)item["text"]!);
    }

    [Fact]
    public void A_missing_store_shows_no_store_beacons_and_says_the_data_is_missing()
    {
        Assert.False(File.Exists(fixture.Repo.DatabasePath));

        JsonAssert.Equal($$"""{"nothing_waiting":true,"notes":["{{DeskView.StoreMissing}}"],"beacons":[]}""", Desk());
        Assert.False(File.Exists(fixture.Repo.DatabasePath));
    }

    [Fact]
    public void The_desk_keeps_no_state_and_writes_nothing()
    {
        fixture.WriteSpec("001-a", "Draft");
        fixture.Question("Hodor", "q");
        fixture.MergeRequest("b");
        var before = Snapshot();

        var first = DeskText();
        var second = DeskText();

        Assert.Equal(first, second);
        Assert.Equal(before, Snapshot());
    }

    [Fact]
    public void A_request_already_decided_and_acted_on_does_not_return()
    {
        var request = fixture.MergeRequest("b");
        var decision = fixture.Report(new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "commander",
            ["agent"] = "Commander",
            ["kind"] = "decision",
            ["detail"] = new JsonObject { ["choice"] = "approve", ["request_id"] = request },
        });
        fixture.Report(new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "agent",
            ["agent"] = "Picard",
            ["kind"] = "decision_acted",
            ["detail"] = new JsonObject { ["decision_id"] = decision },
        });

        Assert.Empty(Desk()["beacons"]!.AsArray());
    }

    [Fact]
    public void A_deferred_request_stays_marked_deferred()
    {
        var request = fixture.MergeRequest("b");
        fixture.Report(new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "commander",
            ["agent"] = "Commander",
            ["kind"] = "decision",
            ["detail"] = new JsonObject { ["choice"] = "defer", ["request_id"] = request },
        });

        Assert.True((bool)Beacon(Desk(), "merge")["items"]![0]!["deferred"]!);
    }

    /// <summary>Every file under the fixture with its hash, without SQLite's read side files.</summary>
    private SortedDictionary<string, string> Snapshot()
    {
        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(fixture.Repo.Root, "*", SearchOption.AllDirectories))
        {
            if (file.EndsWith("-wal", StringComparison.Ordinal) || file.EndsWith("-shm", StringComparison.Ordinal))
            {
                continue;
            }

            files[file] = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));
        }

        return files;
    }
}
