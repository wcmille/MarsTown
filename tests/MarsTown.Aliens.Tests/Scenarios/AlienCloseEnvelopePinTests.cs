using System.Text.Json.Nodes;
using MarsTown.Aliens.Tests.Harness;
using MarsTown.Store;

namespace MarsTown.Aliens.Tests.Scenarios;

/// <summary>Pins the whole report the lost-alien closer writes: the game's envelope, its kind, place type, message and detail.</summary>
public sealed class AlienCloseEnvelopePinTests : IDisposable
{
    private readonly AlienStore s = new();

    public void Dispose() => s.Dispose();

    private static string Envelope(JsonNode row) => string.Join(
        " | ",
        new[] { "template_version", "actor", "agent", "kind", "place_type", "message", "detail" }.Select(key => $"{key}={row[key]?.ToJsonString()}"));

    [Fact]
    public void A_lost_alien_is_closed_with_the_games_envelope_at_the_alien_attack_site()
    {
        var report = s.Report(Reports.BugFound(new Bug("B1")));
        s.Report(Reports.GameResults(1));

        new LostAlienCloser(s.Store(), s.Clock).Close();

        var close = s.Store().History(new HistoryFilter { Kind = "alien_closed" }).Rows.Single();
        Assert.Equal(
            $"template_version=2 | actor=\"commander\" | agent=\"MarsTown\" | kind=\"alien_closed\" | place_type=\"alien-attack-site\""
            + $" | message=\"Alien {report}-0 closed as lost: no test named it by Start new day.\" | detail={{\"alien\":\"{report}-0\",\"reason\":\"lost\"}}",
            Envelope(close));
    }
}
