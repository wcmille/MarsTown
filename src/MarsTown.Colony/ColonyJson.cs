using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using MarsTown.Colony.Model;

namespace MarsTown.Colony;

/// <summary>
/// Writes the colony as stable, ordered JSON (contracts/colony-json.md, FR-018): properties in a fixed order,
/// lists ordered by <see cref="ColonyModel.Ordered"/>, nulls written, <c>progress</c> rounded to four decimals,
/// LF only, one final LF. Compact unless <c>pretty</c>.
/// </summary>
public static class ColonyJson
{
    public static string Write(ColonyModel colony, bool pretty = false) =>
        Document(writer => WriteColony(writer, colony.Ordered()), pretty);

    /// <summary>
    /// A JSON document as the colony writes it: LF only, text written as data, one final LF; compact unless
    /// <paramref name="pretty"/>. The desk writes its section the same way.
    /// </summary>
    internal static string Document(Action<Utf8JsonWriter> write, bool pretty = false)
    {
        var options = new JsonWriterOptions
        {
            Indented = pretty,
            NewLine = "\n",
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer, options))
        {
            write(writer);
        }

        return Encoding.UTF8.GetString(buffer.ToArray()) + "\n";
    }

    private static void WriteColony(Utf8JsonWriter w, ColonyModel colony)
    {
        w.WriteStartObject();
        w.WriteNumber("model_version", ColonyModel.ModelVersion);
        WriteList(w, "features", colony.Features, WriteFeature);
        var extensions = colony.Extensions;
        WriteList(w, "agents", colony.Agents, (w, a) =>
        {
            WriteAgent(w, a);
            WriteExtra(w, extensions.AgentFields(a.Name));
        });
        WriteList(w, "places", colony.Places, (w, p) =>
        {
            w.WriteString("id", p.Id);
            w.WriteString("type", p.Type);
            if (p.Locked is { } locked)
            {
                w.WriteBoolean("locked", locked);
            }

            WriteExtra(w, extensions.PlaceFields(p.Id));
        });
        WriteList(w, "objects", colony.Objects, (w, o) =>
        {
            w.WriteString("id", o.Id);
            w.WriteString("kind", o.Kind);
            w.WriteString("place", o.Place);
            w.WriteString("label", o.Label);
        });
        WriteList(w, "trash", colony.Trash, (w, t) =>
        {
            w.WriteString("kind", t.Kind);
            w.WriteString("name", t.Name);
            w.WriteString("reason", t.Reason);
            WriteExtra(w, extensions.TrashFields(t.Kind, t.Name));
        });
        WriteList(w, "messages", colony.Messages, (w, m) =>
        {
            w.WriteString("from", m.From);
            w.WriteString("text", m.Text);
            w.WriteString("recorded_at", m.RecordedAt);
        });
        WriteList(w, "review_flags", colony.ReviewFlags, (w, r) =>
        {
            w.WriteString("feature", r.Feature);
            w.WriteString("from", r.From);
            w.WriteString("to", r.To);
            w.WriteString("changed_by", r.ChangedBy);
        });
        WriteList(w, "warnings", colony.Warnings, (w, x) =>
        {
            w.WriteString("code", x.Code);
            w.WriteString("subject", x.Subject);
            w.WriteString("message", x.Message);
        });
        WriteExtra(w, extensions.TopLevel);
        w.WriteEndObject();
    }

    /// <summary>Contributor output (research R17): after the core properties, in the order written. The desk writes its beacons' fields the same way.</summary>
    internal static void WriteExtra(Utf8JsonWriter w, IEnumerable<KeyValuePair<string, JsonNode?>> fields)
    {
        foreach (var (name, value) in fields)
        {
            w.WritePropertyName(name);
            if (value is null)
            {
                w.WriteNullValue();
            }
            else
            {
                value.WriteTo(w);
            }
        }
    }

    private static void WriteFeature(Utf8JsonWriter w, Feature f)
    {
        w.WriteString("id", f.Id);
        WriteNullable(w, "number", f.Number);
        w.WriteString("name", f.Name);
        w.WriteString("status", f.Status);
        w.WriteString("status_text", f.StatusText);
        WriteNullable(w, "status_synced", f.StatusSynced);
        w.WriteString("stage", f.Stage);
        w.WriteNumber("tasks_done", f.TasksDone);
        w.WriteNumber("tasks_remaining", f.TasksRemaining);
        w.WriteBoolean("placeholder_height", f.PlaceholderHeight);
        w.WriteNumber("progress", Math.Round(f.Progress, 4, MidpointRounding.AwayFromZero));
        WriteNullable(w, "tasks_tentative_done", f.TasksTentativeDone);
    }

    private static void WriteAgent(Utf8JsonWriter w, AgentInfo a)
    {
        w.WriteString("name", a.Name);
        w.WriteBoolean("known", a.Known);
        w.WriteString("house", a.House);
        w.WriteStartArray("workplace_types");
        foreach (var type in a.WorkplaceTypes)
        {
            w.WriteStringValue(type);
        }

        w.WriteEndArray();
        w.WriteString("place", a.Place);
        if (a.LastReport is not { } report)
        {
            w.WriteNull("last_report");
            return;
        }


        w.WriteStartObject("last_report");
        w.WriteString("kind", report.Kind);
        w.WriteString("feature", report.Feature);
        w.WriteString("place_type", report.PlaceType);
        w.WriteString("recorded_at", report.RecordedAt);
        w.WriteBoolean("live", report.Live);
        w.WriteEndObject();
    }

    /// <summary>An array <paramref name="name"/> of one object per item, each written by <paramref name="writeItem"/>.</summary>
    internal static void WriteList<T>(Utf8JsonWriter w, string name, IReadOnlyList<T> items, Action<Utf8JsonWriter, T> writeItem)
    {
        w.WriteStartArray(name);
        foreach (var item in items)
        {
            w.WriteStartObject();
            writeItem(w, item);
            w.WriteEndObject();
        }

        w.WriteEndArray();
    }

    private static void WriteNullable(Utf8JsonWriter w, string name, int? value)
    {
        if (value is { } v)
        {
            w.WriteNumber(name, v);
        }
        else
        {
            w.WriteNull(name);
        }
    }

    private static void WriteNullable(Utf8JsonWriter w, string name, bool? value)
    {
        if (value is { } v)
        {
            w.WriteBoolean(name, v);
        }
        else
        {
            w.WriteNull(name);
        }
    }
}
