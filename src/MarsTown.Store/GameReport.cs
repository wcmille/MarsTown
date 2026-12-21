using System.Text.Json.Nodes;

namespace MarsTown.Store;

/// <summary>The reports the game itself writes: template v2, by the commander, as the agent <c>MarsTown</c>.</summary>
public static class GameReport
{
    /// <summary>The agent name the game reports as.</summary>
    public const string Agent = "MarsTown";

    /// <summary>A template v2 report by the commander as <see cref="Agent"/>, with the given kind, place type, message and detail.</summary>
    public static JsonObject Envelope(string kind, string placeType, string message, JsonObject detail) => new()
    {
        ["template_version"] = 2,
        ["actor"] = "commander",
        ["agent"] = Agent,
        ["kind"] = kind,
        ["place_type"] = placeType,
        ["message"] = message,
        ["detail"] = detail,
    };
}
