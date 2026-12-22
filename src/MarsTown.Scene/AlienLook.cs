namespace MarsTown.Scene;

/// <summary>
/// Feature 018's triage look, the one place its numbers live (FR-003, FR-011; docs/style-guide/aliens.md): the size of
/// an alien by its priority and the dark green of an alien nobody has triaged.
/// </summary>
internal static class AlienLook
{
    /// <summary>The body color of an unknown alien in every filled state (open, wounded, dead).</summary>
    internal static readonly Rgba Unknown = new(0x2a, 0x7f, 0x3a);

    /// <summary>How many times the normal size an alien of <paramref name="priority"/> is drawn: high 1.4, low 0.7, else 1.</summary>
    internal static double Scale(string priority) => priority switch
    {
        "high" => 1.4,
        "low" => 0.7,
        _ => 1.0,
    };

    /// <summary>The priority in words for the hover text (FR-009): "High (1)", "Medium (2)", "Low (3)" or "Unknown".</summary>
    internal static string Words(string priority) => priority switch
    {
        "high" => "High (1)",
        "medium" => "Medium (2)",
        "low" => "Low (3)",
        _ => "Unknown",
    };

    /// <summary>True for an alien nobody has triaged: any word but high, medium and low.</summary>
    internal static bool IsUnknown(string priority) => priority is not ("high" or "medium" or "low");
}
