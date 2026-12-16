using System.Text.Json.Nodes;

namespace MarsTown.Colony.Tests.Harness;

/// <summary>Structural JSON equality that fails with the path of each difference (see <see cref="JsonDiff"/>).</summary>
public static class JsonAssertions
{
    public static void Equal(string expected, JsonNode? actual)
    {
        var differences = JsonDiff.Differences(JsonNode.Parse(expected), actual);
        Assert.True(differences.Count == 0, string.Join('\n', differences));
    }
}
