using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace MarsTown.Scene.Tests;

/// <summary>
/// Pins the map's draw list of one beacon per kind (shape, color, stem, count position and hover label), with a short
/// and a three-digit count, so moving the per-kind look into one table keeps every pixel. A digest stands for the
/// list; <see cref="Dump"/> is in the failure message.
/// </summary>
public sealed class BeaconLookPinTests
{
    [Theory]
    [InlineData("draft-spec", 1, "5345D5ABC8BF6306")]
    [InlineData("draft-spec", 123, "3A0A716E57765155")]
    [InlineData("question", 1, "A1ECB346BD6E6E43")]
    [InlineData("question", 123, "3340A260FDFCEDED")]
    [InlineData("merge", 1, "5608119C532C839D")]
    [InlineData("merge", 123, "EE5D07E64EF648DC")]
    [InlineData("scrooge-finding", 1, "04B42D941533BEF8")]
    [InlineData("scrooge-finding", 123, "234E23F01434B4FD")]
    [InlineData("xavier-suggestion", 1, "01D342CA50A713E4")]
    [InlineData("xavier-suggestion", 123, "2253DA4A272CF66D")]
    [InlineData("carol-list", 1, "F5A11255842EE829")]
    [InlineData("carol-list", 123, "D6669B41D666C459")]
    [InlineData("some-new-kind", 1, "9B2EECEEB76E8DA0")]
    [InlineData("some-new-kind", 123, "13A47B74EAC95351")]
    public void A_beacon_of_each_kind_draws_as_before(string kind, int count, string digest)
    {
        var scene = SceneBuilder.Build(ColonyView.Empty with { Beacons = [new BeaconView(kind, "data-core", "Label of " + kind, count, 0)] });

        var dump = Dump(scene.Primitives.Concat(scene.Labels).Where(p => p.ObjectId == "beacon:" + kind));

        Assert.True(Digest(dump) == digest, $"pin {kind} {count} digest {Digest(dump)} of:\n{dump}");
    }

    internal static string Digest(string dump) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(dump)))[..16];

    internal static string Dump(IEnumerable<Primitive> primitives) => string.Join('\n', primitives.Select(One));

    private static string One(Primitive p) => p switch
    {
        PolygonPrimitive g => $"polygon {g.Kind} {g.Part} {g.Fill} {g.Color} {g.OutlineColor} {g.Dashed} {string.Join(' ', g.Points.Select(Xy))}",
        LinePrimitive l => $"line {l.Kind} {l.Part} {Xy(l.From)} {Xy(l.To)} {l.Color} {l.Dashed} {l.Faint}",
        TextPrimitive t => $"text {t.Kind} {t.Part} '{t.Text}' {Xy(t.Position)} {t.Scale} {t.Color}",
        _ => p.ToString(),
    };

    private static string Xy(Point2 p) => string.Create(CultureInfo.InvariantCulture, $"{p.X},{p.Y}");
}
