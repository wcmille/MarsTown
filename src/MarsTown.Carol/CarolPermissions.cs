using MarsTown.Colony.Permissions;

namespace MarsTown.Carol;

/// <summary>Feature 010's row in 003's permission table (template-v2.md section 9, research R9).</summary>
public static class CarolPermissions
{
    public const string ApproveCarolList = "approve-carol-list";

    public const string Owner = "feature 10";

    /// <summary>Adds <c>approve-carol-list</c>, commander only, to <paramref name="table"/> and returns it.</summary>
    public static PermissionTable Register(PermissionTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        table.Register(ApproveCarolList, [Actor.Commander], Owner, "only the commander may approve Carol's list");
        return table;
    }

    /// <summary>The game's table with this feature's row.</summary>
    public static PermissionTable Default() => Register(PermissionTable.Default);

    /// <summary>True when <paramref name="actor"/> (the wire name) may approve Carol's list in <paramref name="table"/>.</summary>
    public static bool MayApprove(PermissionTable table, string actor) =>
        table.Find(ApproveCarolList) is { } row && Actors.Parse(actor) is { } parsed && row.Allows(parsed);
}
