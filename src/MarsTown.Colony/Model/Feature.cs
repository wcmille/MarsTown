namespace MarsTown.Colony.Model;

/// <summary>A feature and its building (data-model.md <c>Feature</c>).</summary>
public sealed record Feature(
    string Id,
    int? Number,
    string Name,
    string Status,
    string? StatusText,
    bool? StatusSynced,
    string Stage,
    int TasksDone,
    int TasksRemaining,
    bool PlaceholderHeight,
    double Progress);

/// <summary>The two statuses a feature can have (research R2).</summary>
public static class FeatureStatus
{
    public const string Draft = "Draft";
    public const string Planned = "Planned";
}

/// <summary>Building stages from the artifacts present (research R3).</summary>
public static class Stage
{
    public const string Blueprint = "blueprint";
    public const string Hologram = "hologram";
    public const string AnnotatedHologram = "annotated-hologram";
    public const string Solid = "solid";
}
