using System.Globalization;
using System.Text.Json;
using static MarsTown.Scene.JsonFields;

namespace MarsTown.Scene;

/// <summary>
/// Reads 003's colony JSON (specs/004-map-ui-shell/contracts/colony-input.md) into a <see cref="ColonyView"/>.
/// Unknown fields are ignored; missing or wrongly typed fields take their defaults; bad input gives an empty colony.
/// It never throws on its input (FR-008).
/// </summary>
public static class ColonyReader
{
    /// <summary>The newest colony model version this map reads.</summary>
    public const int KnownModelVersion = 1;

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Watney", "Commander", "StatusSync", "MarsTown",
    };

    public static ColonyView Read(string? json)
    {
        using var document = Parse(json);
        return document?.RootElement.ValueKind == JsonValueKind.Object ? ReadRoot(document.RootElement) : ColonyView.Empty;
    }

    private static ColonyView ReadRoot(JsonElement root)
    {
        var version = Int(root, "model_version") ?? 0;
        if (version > KnownModelVersion)
        {
            var refusal = string.Create(
                CultureInfo.InvariantCulture,
                $"This colony was written by a newer MarsTown (model version {version}); this map reads version {KnownModelVersion}.");
            return ColonyView.Empty with { ModelVersion = version, Refusal = refusal };
        }

        return new ColonyView(
            version,
            Objects(root, "features").Select(ReadFeature).ToList(),
            Objects(root, "agents").Select(ReadAgent).OfType<AgentView>().ToList(),
            Objects(root, "warnings").Select(w => new WarningView(Str(w, "code"), Str(w, "subject"), Str(w, "message"))).ToList(),
            Objects(root, "objects").Select(o => Str(o, "kind")).OfType<string>().Distinct(StringComparer.Ordinal).ToList(),
            null)
        {
            PresenceAt = Str(root, "presence_at"),
            Alien = Child(root, "aliens") is JsonElement aliens ? ReadAlienSite(aliens) : null,
        };
    }

    /// <summary>
    /// Feature 009's <c>aliens</c> section: <c>floyd</c>, <c>count</c>, <c>open_wounded</c> and <c>shapes</c> are
    /// required, and every shape needs its id, state, posture and slot; anything missing gives no site. At most
    /// <see cref="AlienSiteView.MaxShapes"/> shapes are kept.
    /// </summary>
    private static AlienSiteView? ReadAlienSite(JsonElement aliens)
    {
        if (Str(aliens, "floyd") is not string floyd || Int(aliens, "count") is not int count || Int(aliens, "open_wounded") is not int openWounded
            || !aliens.TryGetProperty("shapes", out var list) || list.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var shapes = list.EnumerateArray().Select(ReadAlienShape).ToList();
        return shapes.Contains(null)
            ? null
            : new AlienSiteView(floyd, count, openWounded, Bool(aliens, "stale") ?? false, [.. shapes.OfType<AlienShapeView>().Take(AlienSiteView.MaxShapes)]);
    }

    private static AlienShapeView? ReadAlienShape(JsonElement s) =>
        s.ValueKind == JsonValueKind.Object && Str(s, "id") is string id && Str(s, "state") is string state && Str(s, "posture") is string posture && Int(s, "slot") is int slot
            ? new AlienShapeView(id, state, posture, Bool(s, "stale") ?? false, Str(s, "source"), Str(s, "worktree"), Str(s, "branch"), slot)
            : null;

    private static FeatureView ReadFeature(JsonElement f) => new(
        Str(f, "id"),
        Int(f, "number"),
        Str(f, "name"),
        Str(f, "status"),
        Bool(f, "status_synced"),
        Str(f, "stage"),
        Int(f, "tasks_done") ?? 0,
        Int(f, "tasks_remaining") ?? 0,
        Bool(f, "placeholder_height") ?? false,
        Double(f, "progress") ?? 0.0)
    {
        TasksTentativeDone = Int(f, "tasks_tentative_done"),
    };

    private static AgentView? ReadAgent(JsonElement a)
    {
        var name = Str(a, "name");
        return string.IsNullOrWhiteSpace(name) || ReservedNames.Contains(name)
            ? null
            : new AgentView(name, Str(a, "house"), Str(a, "place")) { Presence = [.. Objects(a, "presence").Select(ReadPresence).OfType<PresenceView>()] };
    }

    /// <summary>A presence row of feature 005; one without a state or an animation is skipped.</summary>
    private static PresenceView? ReadPresence(JsonElement p)
    {
        var state = Str(p, "state");
        var animation = Str(p, "animation");
        if (state is null || animation is null)
        {
            return null;
        }

        var walk = Child(p, "walk") is JsonElement w && Str(w, "started_at") is string started && Str(w, "ends_at") is string ends
            ? new WalkView(Str(w, "from"), Str(w, "to"), started, ends)
            : null;
        return new PresenceView(state, animation, Str(p, "place"), Bool(p, "inside_building") ?? false, walk, Str(p, "label"));
    }
}
