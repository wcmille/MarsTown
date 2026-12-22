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

    /// <summary>003's reserved names (<c>Colony.Registry.ReservedNames</c>, pinned by a test); the scene does not reference the colony model.</summary>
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
            Alien = Child(root, "aliens") is JsonElement aliens ? ReadAlienSites(aliens) : null,
            Findings = [.. Objects(root, "places").Select(ReadPlaceFindings).OfType<PlaceFindingsView>()],
            Beacons = Child(root, "desk") is JsonElement desk ? [.. Objects(desk, "beacons").Select(ReadBeacon).OfType<BeaconView>()] : [],
            Anonymous = [.. Objects(root, "anonymous_presence").Select(ReadAnonymous).OfType<PresenceView>()],
        };
    }

    /// <summary>
    /// A beacon of 006's desk section: its kind and count are required; the place defaults to Watney's data core (an
    /// older desk JSON), the label to the kind. Items whose note is "needs a decision" are counted (014).
    /// </summary>
    private static BeaconView? ReadBeacon(JsonElement b)
    {
        if (Str(b, "kind") is not string kind || Int(b, "count") is not int count)
        {
            return null;
        }

        var needs = Array(b, "items") is JsonElement items ? Objects(items).Count(i => Str(i, "note") == "needs a decision") : 0;
        return new BeaconView(kind, Str(b, "place") ?? BeaconDrawing.DataCore, Str(b, "label") ?? kind, count, needs);
    }

    /// <summary>
    /// Feature 009's <c>aliens</c> section, by site (contracts/aliens-colony-json.md): <c>count</c>, <c>open_wounded</c>
    /// and <c>sites</c> are required; each site needs its index, worktree, Floyd, counts and shapes, and each shape its
    /// id, state, posture and slot. Anything missing drops the whole section, since a partial list would move later
    /// sites to the wrong tiles. At most <see cref="AlienSitesView.MaxSites"/> sites and
    /// <see cref="AlienSiteView.MaxShapes"/> shapes a site are kept.
    /// </summary>
    private static AlienSitesView? ReadAlienSites(JsonElement aliens)
    {
        if (Int(aliens, "count") is not int count || Int(aliens, "open_wounded") is not int openWounded || Array(aliens, "sites") is not JsonElement list)
        {
            return null;
        }

        var sites = list.EnumerateArray().Select(ReadAlienSite).ToList();
        return sites.Contains(null)
            ? null
            : new AlienSitesView(
                count,
                openWounded,
                Bool(aliens, "stale") ?? false,
                [.. sites.OfType<AlienSiteView>().Take(AlienSitesView.MaxSites)],
                Int(aliens, "hidden_sites") ?? 0,
                Int(aliens, "hidden_open_wounded") ?? 0);
    }

    private static AlienSiteView? ReadAlienSite(JsonElement s)
    {
        if (s.ValueKind != JsonValueKind.Object || Int(s, "index") is not int index || Str(s, "worktree") is not string worktree
            || Str(s, "floyd") is not string floyd || Int(s, "count") is not int count || Int(s, "open_wounded") is not int openWounded
            || Array(s, "shapes") is not JsonElement list)
        {
            return null;
        }

        var shapes = list.EnumerateArray().Select(ReadAlienShape).ToList();
        return shapes.Contains(null)
            ? null
            : new AlienSiteView(index, worktree, Str(s, "branch"), floyd, count, openWounded, Bool(s, "stale") ?? false, [.. shapes.OfType<AlienShapeView>().Take(AlienSiteView.MaxShapes)]);
    }

    private static AlienShapeView? ReadAlienShape(JsonElement s) =>
        s.ValueKind == JsonValueKind.Object && Str(s, "id") is string id && Str(s, "state") is string state && Str(s, "posture") is string posture && Int(s, "slot") is int slot
            ? new AlienShapeView(id, state, posture, Bool(s, "stale") ?? false, Str(s, "source"), Str(s, "worktree"), Str(s, "branch"), slot, AlienPriorityOf(s))
            : null;

    /// <summary>018 FR-010: a shape's priority word; a missing or unrecognised one reads <c>unknown</c>.</summary>
    private static string AlienPriorityOf(JsonElement s) =>
        Str(s, "priority") is "high" or "medium" or "low" ? Str(s, "priority")! : "unknown";

    /// <summary>A place's open findings (014 <c>places[].findings</c>); null for a place with none. An entry without an id and a title is skipped.</summary>
    private static PlaceFindingsView? ReadPlaceFindings(JsonElement place)
    {
        if (Str(place, "id") is not string id || Array(place, "findings") is not JsonElement list)
        {
            return null;
        }

        var findings = Objects(list)
            .Select(f => Str(f, "id") is string fid && Str(f, "title") is string title ? new FindingView(fid, title, Bool(f, "needs_decision") ?? false) : null)
            .OfType<FindingView>()
            .ToList();
        return findings.Count == 0 ? null : new PlaceFindingsView(id, [.. findings]);
    }

    private static JsonElement? Array(JsonElement e, string name) =>
        e.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array ? list : null;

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
        return string.IsNullOrWhiteSpace(name) || ReservedNames.Contains(name.Trim())
            ? null
            : new AgentView(name, Str(a, "house"), Str(a, "place"))
            {
                Presence = [.. Objects(a, "presence").Select(ReadPresence).OfType<PresenceView>()],
                WorkplaceTypes = [.. Strings(a, "workplace_types")],
            };
    }

    /// <summary>The string items of the array <paramref name="name"/>; other items are skipped.</summary>
    private static IEnumerable<string> Strings(JsonElement e, string name) =>
        Array(e, name) is JsonElement list
            ? list.EnumerateArray().Where(i => i.ValueKind == JsonValueKind.String).Select(i => i.GetString()!)
            : [];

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
            ? new WalkView(Str(w, "from"), Str(w, "to"), started, ends) { FromFile = Str(w, "from_file"), ToFile = Str(w, "to_file") }
            : null;
        return new PresenceView(state, animation, Str(p, "place"), Bool(p, "inside_building") ?? false, walk, Str(p, "label"))
        {
            WorktreePath = Str(p, "worktree_path"),
            Branch = Str(p, "branch"),
        };
    }

    /// <summary>
    /// An anonymous agent's row (017): a presence row plus its name and file. A row that sleeps or is at a house is
    /// dropped, since an anonymous agent has no house and is never drawn in one.
    /// </summary>
    private static PresenceView? ReadAnonymous(JsonElement p) =>
        ReadPresence(p) is { } row && row.State != "sleeping" && row.Animation != "sleeping" && Bool(p, "at_house") != true
            ? row with { Name = Str(p, "name"), File = Str(p, "file") }
            : null;
}
