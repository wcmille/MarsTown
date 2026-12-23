using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MarsTown.Scene;

namespace MarsTown.Game.Tests.Desk;

/// <summary>
/// Pins the list panel's strip entry of one beacon per kind (shape, color and count position), with a short and a
/// three-digit count, so moving the per-kind look into one table keeps every pixel. A digest stands for the list; the
/// dump is in the failure message.
/// </summary>
public class BeaconStripPinTests
{
    [Theory]
    [InlineData("draft-spec", 1, "29FB4D19FD2C8721")]
    [InlineData("draft-spec", 123, "4BA1DC19BE97E1D5")]
    [InlineData("question", 1, "58AE886902BB2648")]
    [InlineData("question", 123, "0959AF7B1E7971A6")]
    [InlineData("merge", 1, "BDA13E5178551652")]
    [InlineData("merge", 123, "42B885E5642CADA0")]
    [InlineData("scrooge-finding", 1, "4F312F5EE2895FD9")]
    [InlineData("scrooge-finding", 123, "0512DD7C81209D8F")]
    [InlineData("xavier-suggestion", 1, "73A00E495178D81C")]
    [InlineData("xavier-suggestion", 123, "D2699DAE6A69F9DD")]
    [InlineData("carol-list", 1, "DE9DDE19B26F6F3C")]
    [InlineData("carol-list", 123, "D4506C8E6738659B")]
    [InlineData("some-new-kind", 1, "DE9DDE19B26F6F3C")]
    [InlineData("some-new-kind", 123, "D4506C8E6738659B")]
    public void A_strip_entry_of_each_kind_draws_as_before(string kind, int count, string digest)
    {
        var desk = $$"""{"nothing_waiting":false,"notes":[],"beacons":[{"kind":"{{kind}}","place":"data-core","label":"L","count":{{count}},"items":[]}]}""";
        var scene = BeaconPanelTests.Build(desk);

        var dump = string.Join('\n', scene.Primitives.Where(p => p.ObjectId == "strip:" + kind || p.Part == "strip_caption").Select(One));
        var actual = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(dump)))[..16];

        Assert.True(actual == digest, $"pin {kind} {count} digest {actual} of:\n{dump}");
    }

    private static string One(Primitive p) => p switch
    {
        PolygonPrimitive g => $"polygon {g.Part} {g.Fill} {g.Color} {g.OutlineColor} {g.Dashed} {string.Join(' ', g.Points.Select(Xy))}",
        TextPrimitive t => $"text {t.Part} '{t.Text}' {Xy(t.Position)} {t.Scale} {t.Color}",
        _ => p.ToString(),
    };

    private static string Xy(Point2 p) => string.Create(CultureInfo.InvariantCulture, $"{p.X},{p.Y}");
}
