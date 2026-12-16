using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MarsTown.Colony.Tests.Harness;

/// <summary>
/// Structural JSON comparison that names where values differ: one line per difference, as
/// <c>$.path: expected X, actual Y</c>. Property order does not matter; array order does.
/// </summary>
public static class JsonDiff
{
    private const string Missing = "missing";

    public static IReadOnlyList<string> Differences(JsonNode? expected, JsonNode? actual)
    {
        var differences = new List<string>();
        Compare("$", expected, actual, differences);
        return differences;
    }

    private static void Compare(string path, JsonNode? expected, JsonNode? actual, List<string> differences)
    {
        switch (expected, actual)
        {
            case (JsonObject e, JsonObject a):
                CompareObjects(path, e, a, differences);
                break;
            case (JsonArray e, JsonArray a):
                CompareArrays(path, e, a, differences);
                break;
            default:
                if (!JsonNode.DeepEquals(expected, actual))
                {
                    differences.Add($"{path}: expected {Show(expected)}, actual {Show(actual)}");
                }

                break;
        }
    }

    private static void CompareObjects(string path, JsonObject expected, JsonObject actual, List<string> differences)
    {
        var names = expected.Select(p => p.Key).Union(actual.Select(p => p.Key)).Order(StringComparer.Ordinal);
        foreach (var name in names)
        {
            var childPath = $"{path}.{name}";
            var inExpected = expected.TryGetPropertyValue(name, out var e);
            var inActual = actual.TryGetPropertyValue(name, out var a);
            if (inExpected && inActual)
            {
                Compare(childPath, e, a, differences);
            }
            else
            {
                differences.Add($"{childPath}: expected {(inExpected ? Show(e) : Missing)}, actual {(inActual ? Show(a) : Missing)}");
            }
        }
    }

    private static void CompareArrays(string path, JsonArray expected, JsonArray actual, List<string> differences)
    {
        if (expected.Count != actual.Count)
        {
            differences.Add($"{path}: expected {expected.Count} items, actual {actual.Count}");
        }

        for (var i = 0; i < Math.Max(expected.Count, actual.Count); i++)
        {
            var childPath = $"{path}[{i}]";
            if (i < expected.Count && i < actual.Count)
            {
                Compare(childPath, expected[i], actual[i], differences);
            }
            else
            {
                differences.Add($"{childPath}: expected {(i < expected.Count ? Show(expected[i]) : Missing)}, actual {(i < actual.Count ? Show(actual[i]) : Missing)}");
            }
        }
    }

    private static readonly JsonSerializerOptions Readable = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static string Show(JsonNode? node) => node is null ? "null" : node.ToJsonString(Readable);
}
