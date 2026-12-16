namespace MarsTown.Colony.Registry;

/// <summary>The place registry: stable type names (FR-006, research R6; the two offices from template-v2 section 9).</summary>
public static class PlaceTypes
{
    public const string ConstructionSite = "construction-site";
    public const string ColonyCenter = "colony-center";
    public const string Farm = "farm";
    public const string AlienAttackSite = "alien-attack-site";
    public const string ResearchFacility = "research-facility";
    public const string TrashArea = "trash-area";
    public const string House = "house";
    public const string DataCore = "data-core";
    public const string ArchitecturePlace = "architecture-place";
    public const string AuditOffice = "audit-office";
    public const string ReviewOffice = "review-office";

    public static IReadOnlyList<string> All { get; } =
    [
        ConstructionSite, ColonyCenter, Farm, AlienAttackSite, ResearchFacility, TrashArea, House, DataCore, ArchitecturePlace,
        AuditOffice, ReviewOffice,
    ];

    /// <summary>A place type as the registry names it: trimmed, lower case, spaces and underscores made hyphens.</summary>
    public static string Normalize(string value) =>
        string.Join('-', value.Trim().ToLowerInvariant().Split([' ', '\t', '_'], StringSplitOptions.RemoveEmptyEntries));

    public static bool IsKnown(string type) => All.Contains(type, StringComparer.Ordinal);
}
