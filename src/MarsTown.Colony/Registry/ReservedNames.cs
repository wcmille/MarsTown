namespace MarsTown.Colony.Registry;

/// <summary>
/// Names that are not agents (template-v2 section 5, research R14): their reports stay in the store, but the colony
/// gives them no agent entry, no house, no place and no warning. Compared case-insensitively.
/// </summary>
public static class ReservedNames
{
    public static IReadOnlyList<string> All { get; } = ["Commander", "Watney", "StatusSync", "MarsTown"];

    public static bool IsReserved(string name) => All.Contains(name, StringComparer.OrdinalIgnoreCase);
}
