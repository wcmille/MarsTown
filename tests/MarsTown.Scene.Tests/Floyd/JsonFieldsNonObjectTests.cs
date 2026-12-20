using System.Reflection;
using System.Text.Json;

namespace MarsTown.Scene.Tests.Floyd;

public sealed class JsonFieldsNonObjectTests
{
    [Fact]
    public void Helpers_return_null_for_non_object_json_element()
    {
        var type = typeof(ColonyReader).Assembly.GetType("MarsTown.Scene.JsonFields", throwOnError: true)!;
        using var doc = JsonDocument.Parse("[1, 2, 3]");
        var array = doc.RootElement;

        foreach (var name in new[] { "Child", "Str", "Int", "Long", "Double", "Bool" })
        {
            var method = type.GetMethod(name, BindingFlags.Public | BindingFlags.Static)!;
            var result = method.Invoke(null, [array, "missing"]);
            Assert.Null(result);
        }
    }
}
