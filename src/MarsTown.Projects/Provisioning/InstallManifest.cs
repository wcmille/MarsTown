using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using MarsTown.Store;

namespace MarsTown.Projects.Provisioning;

/// <summary>One item MarsTown created: a file with its hash and size and template, or a folder (data-model "manifest.json").</summary>
public sealed record ManifestEntry(string Id, string Path, string Mode, string? Sha256, int? Size, string? Template);

/// <summary><c>.marstown/manifest.json</c> (version 1): the install record that uninstall trusts (D16).</summary>
public sealed record InstallManifest(int Version, IReadOnlyList<ManifestEntry> Items)
{
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    /// <summary>A key given twice makes the file one this version cannot trust.</summary>
    private static readonly JsonDocumentOptions StrictJson = new() { AllowDuplicateProperties = false };

    public static InstallManifest Empty { get; } = new(CurrentVersion, []);

    /// <summary>The manifest, or null when it is not one this version can trust (not JSON, wrong shape, an unsafe path).</summary>
    public static InstallManifest? Read(byte[] bytes)
    {
        try
        {
            if (JsonNode.Parse(bytes, documentOptions: StrictJson) is not JsonObject json || json["version"] is not JsonValue version || !version.TryGetValue<int>(out var number))
            {
                return null;
            }

            if (number != CurrentVersion)
            {
                return new InstallManifest(number, []);
            }

            var itemsNode = json["items"];
            if (itemsNode is not null and not JsonArray)
            {
                return null;
            }

            var items = (itemsNode as JsonArray ?? new JsonArray()).Select(EntryOf).ToList();
            return items.Contains(null) ? null : new InstallManifest(number, [.. items.OfType<ManifestEntry>()]);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>One item, or null when a field is missing, the path is unsafe or a file has no hash.</summary>
    private static ManifestEntry? EntryOf(JsonNode? node)
    {
        if (Text(node, "id") is not { } id || Text(node, "path") is not { } path || Text(node, "mode") is not { } mode)
        {
            return null;
        }

        var size = node!["size"] is JsonValue value && value.TryGetValue<int>(out var n) ? n : (int?)null;
        var entry = new ManifestEntry(id, path, mode, Text(node, "sha256"), size, Text(node, "template"));
        return SafePath(path) && (mode == "Folder" || (mode == "Create" && entry.Sha256 is not null)) ? entry : null;
    }

    private static string? Text(JsonNode? node, string name) =>
        node is JsonObject json && json[name] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    /// <summary>The bytes of <paramref name="manifest"/> with <paramref name="added"/> appended (an entry with the same path is replaced in place).</summary>
    public static byte[] Write(InstallManifest manifest, IReadOnlyList<ManifestEntry> added, IClock clock)
    {
        var items = manifest.Items.ToList();
        foreach (var entry in added)
        {
            var at = items.FindIndex(i => string.Equals(i.Path, entry.Path, StringComparison.OrdinalIgnoreCase));
            if (at >= 0)
            {
                items[at] = entry;
            }
            else
            {
                items.Add(entry);
            }
        }

        var json = new JsonObject
        {
            ["version"] = CurrentVersion,
            ["installedBy"] = "MarsTown",
            ["installedAt"] = ColonyStore.FormatTime(clock.UtcNow),
            ["items"] = new JsonArray([.. items.Select(Node)]),
        };
        return new UTF8Encoding(false).GetBytes(json.ToJsonString(Indented) + "\n");
    }

    /// <summary>A project-relative path with forward slashes, no root, no <c>..</c>, no stream or drive syntax.</summary>
    public static bool SafePath(string path) =>
        path.Length > 0
        && !path.Contains('\\', StringComparison.Ordinal)
        && !path.Contains(':', StringComparison.Ordinal)
        && !path.StartsWith('/')
        && path.Split('/').All(segment => segment.Length > 0 && segment != "." && segment != "..");

    private static JsonNode Node(ManifestEntry entry)
    {
        var node = new JsonObject { ["id"] = entry.Id, ["path"] = entry.Path, ["mode"] = entry.Mode };
        if (entry.Sha256 is not null)
        {
            node["sha256"] = entry.Sha256;
            node["size"] = entry.Size;
            node["template"] = entry.Template;
        }

        return node;
    }
}
