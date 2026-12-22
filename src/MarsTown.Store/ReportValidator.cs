using System.Text;
using System.Text.Json;

namespace MarsTown.Store;

/// <summary>A report that passed validation, with its values.</summary>
public sealed record ValidReport(
    long TemplateVersion,
    string Actor,
    string Agent,
    string Kind,
    string? Feature,
    string? PlaceType,
    string? Message,
    string? DetailJson);

/// <summary>The outcome of validation: either reasons, or a valid report.</summary>
public sealed record ReportValidation(IReadOnlyList<Reason> Reasons, ValidReport? Report)
{
    public bool IsValid => Report is not null;
}

/// <summary>
/// Checks a report against the template by fixed rules only (FR-005, FR-006). The checks run in the same
/// order as the SQL trigger, so the first reason here is the message a direct insert gets.
/// </summary>
public static class ReportValidator
{
    internal static readonly JsonDocumentOptions JsonOptions = new() { MaxDepth = 1000 };

    public static ReportValidation Validate(string reportJson)
    {
        if (Encoding.UTF8.GetByteCount(reportJson) > ReportTemplate.MaxReportBytes)
        {
            return Rejected("$", $"report is larger than {ReportTemplate.MaxReportBytes} bytes");
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(reportJson, JsonOptions);
        }
        catch (JsonException)
        {
            return Rejected("$", "not valid JSON");
        }

        using (document)
        {
            var root = document.RootElement;
            return root.ValueKind == JsonValueKind.Object
                ? new Checker(root).Run()
                : Rejected("$", "report must be a JSON object");
        }
    }

    private static ReportValidation Rejected(string field, string message) => new([new Reason(field, message)], null);

    /// <summary>The values in their order, separated by a comma and a space, as a reason names the allowed ones.</summary>
    private static string List<T>(IEnumerable<T> values) => string.Join(", ", values);

    /// <summary>The string, or null when it holds an escape .NET cannot read, such as a lone surrogate (\ud83d).</summary>
    private static string? TextOf(JsonElement value)
    {
        try
        {
            return value.GetString();
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private sealed class Checker(JsonElement root)
    {
        private readonly List<Reason> reasons = [];
        private readonly List<JsonProperty> properties = [.. root.EnumerateObject()];

        public ReportValidation Run()
        {
            CheckNames();
            var version = CheckVersion();
            var actor = CheckChoice("actor", ReportTemplate.Actors, "actors");
            var agent = CheckText("agent", required: true, ReportTemplate.MaxAgentLength, nonBlank: true);
            var kind = CheckChoice("kind", ReportTemplate.Kinds, "kinds");
            if (kind is not null && version < 2 && ReportTemplate.Version2Kinds.Contains(kind))
            {
                Add("kind", $"kind '{kind}' needs template_version 2");
                kind = null;
            }

            var feature = CheckText("feature", required: false, ReportTemplate.MaxFeatureLength, nonBlank: true);
            var placeType = CheckText("place_type", required: false, ReportTemplate.MaxPlaceTypeLength, nonBlank: true);
            var message = CheckText("message", required: false, ReportTemplate.MaxMessageLength, nonBlank: false);
            var detail = CheckDetail();
            if (kind == "spec_status")
            {
                CheckSpecStatus();
            }

            reasons.AddRange(DetailRules.Check(root.GetRawText()));

            return reasons.Count > 0
                ? new ReportValidation(reasons, null)
                : new ReportValidation([], new ValidReport(version!.Value, actor!, agent!, kind!, feature, placeType, message, detail));
        }

        private void CheckNames()
        {
            foreach (var property in properties.Where(p => !ReportTemplate.Fields.Contains(p.Name)))
            {
                Add(property.Name, $"unknown field '{property.Name}'; allowed fields: {List(ReportTemplate.Fields)}");
            }

            var duplicates = properties.GroupBy(p => p.Name, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key);
            foreach (var name in duplicates)
            {
                Add(name, $"duplicate field '{name}'");
            }
        }

        private long? CheckVersion()
        {
            if (Find("template_version") is not { } value)
            {
                return null;
            }

            if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out var version))
            {
                return Fail<long>("template_version", "'template_version' must be an integer");
            }

            return ReportTemplate.Versions.Any(known => known == version)
                ? version
                : Fail<long>("template_version", $"unknown template version {version}; accepted versions: {List(ReportTemplate.Versions)}");
        }

        private string? CheckChoice(string name, IReadOnlyList<string> allowed, string plural)
        {
            var text = CheckText(name, required: true, maxLength: null, nonBlank: false);
            if (text is null || allowed.Contains(text))
            {
                return text;
            }

            Add(name, $"unknown {name} '{text}'; allowed {plural}: {List(allowed)}");
            return null;
        }

        private string? CheckText(string name, bool required, int? maxLength, bool nonBlank)
        {
            if (Find(name, required) is not { } value)
            {
                return null;
            }

            if (value.ValueKind != JsonValueKind.String)
            {
                Add(name, $"'{name}' must be a string");
                return null;
            }

            if (TextOf(value) is not { } text)
            {
                Add(name, $"'{name}' is not valid Unicode text");
                return null;
            }

            if (nonBlank && text.Trim(' ', '\t', '\n', '\r').Length == 0)
            {
                Add(name, $"'{name}' must not be blank");
                return null;
            }

            if (maxLength is { } max && text.EnumerateRunes().Count() > max)
            {
                Add(name, $"'{name}' must be at most {max} characters");
                return null;
            }

            return text;
        }

        private string? CheckDetail()
        {
            if (Find("detail", required: false) is not { } value)
            {
                return null;
            }

            if (value.ValueKind != JsonValueKind.Object)
            {
                Add("detail", "'detail' must be an object");
                return null;
            }

            var duplicates = value.EnumerateObject()
                .GroupBy(p => p.Name, StringComparer.Ordinal)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key);
            foreach (var name in duplicates)
            {
                Add($"detail.{name}", $"duplicate field 'detail.{name}'");
            }

            return value.GetRawText();
        }

        /// <summary>Kind <c>spec_status</c>: feature and <c>detail.status</c> required; optional who and when (FR-020).</summary>
        private void CheckSpecStatus()
        {
            const string Kind = "for kind 'spec_status'";
            if (Find("feature", required: false) is null)
            {
                Add("feature", $"required field 'feature' is missing {Kind}");
            }

            if (Find("detail", required: false) is not { } detail)
            {
                Add("detail", $"required field 'detail' is missing {Kind}");
                return;
            }

            if (detail.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            if (!detail.TryGetProperty("status", out var status))
            {
                Add("detail.status", $"required field 'detail.status' is missing {Kind}");
            }
            else if (status.ValueKind != JsonValueKind.String)
            {
                Add("detail.status", "'detail.status' must be a string");
            }
            else if (TextOf(status) is not { } text)
            {
                Add("detail.status", "'detail.status' is not valid Unicode text");
            }
            else if (!ReportTemplate.SpecStatuses.Contains(text))
            {
                Add("detail.status", $"unknown status '{text}'; allowed statuses: {List(ReportTemplate.SpecStatuses)}");
            }

            foreach (var name in new[] { "changed_by", "changed_at" })
            {
                if (detail.TryGetProperty(name, out var value) && value.ValueKind != JsonValueKind.String)
                {
                    Add($"detail.{name}", $"'detail.{name}' must be a string");
                }
            }
        }

        /// <summary>The first property of that name; a missing required field is a reason.</summary>
        private JsonElement? Find(string name, bool required = true)
        {
            foreach (var property in properties)
            {
                if (property.Name == name)
                {
                    return property.Value;
                }
            }

            if (required)
            {
                Add(name, $"required field '{name}' is missing");
            }

            return null;
        }

        private T? Fail<T>(string field, string message)
            where T : struct
        {
            Add(field, message);
            return null;
        }

        private void Add(string field, string message) => reasons.Add(new Reason(field, message));
    }
}
