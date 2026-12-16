using System.Text.Json.Nodes;
using MarsTown.Colony.Model;
using MarsTown.Colony.Registry;
using MarsTown.Colony.Sources;

namespace MarsTown.Colony.Contributors;

/// <summary>What a contributor sees: the derived colony, read-only, and the store it came from (null without one).</summary>
public sealed record ColonyContext(ColonyModel Colony, IStoreReader? Store);

/// <summary>
/// A later feature's addition to the colony JSON (research R17): a top-level key, extra fields on agents, places
/// and trash items, and extra map objects of registered kinds. Contributors run after derivation, in registration
/// order; one that throws, or writes what it may not, adds warning <c>contributor-failed</c> and adds nothing.
/// </summary>
public interface IColonyContributor
{
    /// <summary>The contributor's name, used as the warning subject.</summary>
    string Name { get; }

    void Contribute(ColonyContext context, ColonyExtensions extensions);
}

/// <summary>The writer a contributor fills; what it writes appears after the core properties, in order.</summary>
public sealed class ColonyExtensions
{
    private static readonly string[] CoreTopLevel = ["model_version", "features", "agents", "places", "objects", "trash", "messages", "review_flags", "warnings"];
    private static readonly string[] CoreAgent = ["name", "known", "house", "workplace_types", "place", "last_report"];
    private static readonly string[] CorePlace = ["id", "type"];
    private static readonly string[] CoreTrash = ["kind", "name", "reason"];

    private readonly List<KeyValuePair<string, JsonNode?>> topLevel = [];
    private readonly List<(string Key, string Field, JsonNode? Value)> agentFields = [];
    private readonly List<(string Key, string Field, JsonNode? Value)> placeFields = [];
    private readonly List<(string Key, string Field, JsonNode? Value)> trashFields = [];
    private readonly List<MapObject> objects = [];

    public static ColonyExtensions Empty { get; } = new();

    public IReadOnlyList<KeyValuePair<string, JsonNode?>> TopLevel => topLevel;

    public IReadOnlyList<MapObject> Objects => objects;

    public bool IsEmpty => topLevel.Count == 0 && agentFields.Count == 0 && placeFields.Count == 0 && trashFields.Count == 0 && objects.Count == 0;

    public void SetTopLevel(string key, JsonNode? value)
    {
        Refuse(CoreTopLevel.Contains(key) || topLevel.Any(p => p.Key == key), $"top-level key '{key}' is taken");
        topLevel.Add(new(key, value));
    }

    public void SetAgentField(string agent, string field, JsonNode? value) => Add(agentFields, CoreAgent, "agent", agent, field, value);

    public void SetPlaceField(string place, string field, JsonNode? value) => Add(placeFields, CorePlace, "place", place, field, value);

    public void SetTrashField(string kind, string name, string field, JsonNode? value) => Add(trashFields, CoreTrash, "trash item", $"{kind}:{name}", field, value);

    public void AddObject(MapObject mapObject)
    {
        Refuse(!ObjectKinds.All.Contains(mapObject.Kind), $"object kind '{mapObject.Kind}' is not in the registry");
        objects.Add(mapObject);
    }

    /// <summary>The extra fields of the agent, place or trash item, in the order written.</summary>
    public IEnumerable<KeyValuePair<string, JsonNode?>> AgentFields(string agent) => Fields(agentFields, agent);

    public IEnumerable<KeyValuePair<string, JsonNode?>> PlaceFields(string place) => Fields(placeFields, place);

    public IEnumerable<KeyValuePair<string, JsonNode?>> TrashFields(string kind, string name) => Fields(trashFields, $"{kind}:{name}");

    /// <summary>This writer followed by <paramref name="later"/>; refused when the later one reuses a key.</summary>
    public ColonyExtensions Then(ColonyExtensions later)
    {
        var merged = new ColonyExtensions();
        foreach (var source in new[] { this, later })
        {
            foreach (var (key, value) in source.topLevel)
            {
                merged.SetTopLevel(key, value?.DeepClone());
            }

            Copy(source.agentFields, merged.agentFields, CoreAgent, "agent");
            Copy(source.placeFields, merged.placeFields, CorePlace, "place");
            Copy(source.trashFields, merged.trashFields, CoreTrash, "trash item");
            merged.objects.AddRange(source.objects);
        }

        return merged;
    }

    private static void Copy(List<(string Key, string Field, JsonNode? Value)> from, List<(string Key, string Field, JsonNode? Value)> to, string[] core, string what)
    {
        foreach (var (key, field, value) in from)
        {
            Add(to, core, what, key, field, value?.DeepClone());
        }
    }

    private static void Add(List<(string Key, string Field, JsonNode? Value)> fields, string[] core, string what, string key, string field, JsonNode? value)
    {
        Refuse(core.Contains(field) || fields.Any(f => f.Key == key && f.Field == field), $"{what} field '{field}' of '{key}' is taken");
        fields.Add((key, field, value));
    }

    private static IEnumerable<KeyValuePair<string, JsonNode?>> Fields(List<(string Key, string Field, JsonNode? Value)> fields, string key) =>
        fields.Where(f => f.Key == key).Select(f => KeyValuePair.Create(f.Field, f.Value));

    private static void Refuse(bool refused, string message)
    {
        if (refused)
        {
            throw new InvalidOperationException(message);
        }
    }
}
