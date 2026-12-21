using System.Text.RegularExpressions;

namespace MarsTown.Colony.Permissions;

/// <summary>The one table that decides who may do each action (FR-011, data-model.md "Actor, action, permission").</summary>
public sealed partial class PermissionTable
{
    public const string MarkPlanned = "mark-planned";
    public const string StartNewDay = "start-new-day";
    public const string ApproveMerge = "approve-merge";
    public const string DemolishHouse = "demolish-house";
    public const string Say = "say";
    public const string SyncStatus = "sync-status";

    private const string CommanderOnly = "only the commander may";

    private readonly List<GameAction> actions;

    private PermissionTable(IEnumerable<GameAction> rows) => actions = [.. rows];

    /// <summary>The game's table with the six actions of this feature. No action commits, merges or pushes (FR-016).</summary>
    public static PermissionTable Default => new(
    [
        new(MarkPlanned, [Actor.Commander], $"{CommanderOnly} mark a spec Planned"),
        new(StartNewDay, [Actor.Commander], $"{CommanderOnly} start a new day", "feature 8"),
        new(ApproveMerge, [Actor.Commander], $"{CommanderOnly} approve a merge", "feature 6"),
        new(DemolishHouse, [Actor.Commander], $"{CommanderOnly} demolish a house", "feature 11"),
        new(Say, [Actor.Watney], "only Watney speaks as Watney"),
        new(SyncStatus, Actors.All, "anyone may run the status sync"),
    ]);

    public IReadOnlyList<GameAction> Actions => actions;

    /// <summary>
    /// Adds a row for an action of a later feature (research R15). Names are kebab-case and unique. An allowed
    /// registered action answers <c>unavailable</c>, defined by <paramref name="ownedBy"/>, until its feature handles it.
    /// </summary>
    /// <exception cref="ArgumentException">The name exists already or is not kebab-case; the message names it.</exception>
    public GameAction Register(string action, IReadOnlyList<Actor> allowedActors, string ownedBy, string? refusalReason = null)
    {
        if (!KebabCase().IsMatch(action))
        {
            throw new ArgumentException($"action name '{action}' is not kebab-case (lower-case words joined by hyphens)", nameof(action));
        }

        if (Find(action) is not null)
        {
            throw new ArgumentException($"action '{action}' is already in the permission table", nameof(action));
        }

        var row = new GameAction(action, [.. allowedActors], refusalReason ?? $"only {string.Join(" or ", allowedActors.Select(a => a.Name()))} may {action}", ownedBy);
        actions.Add(row);
        return row;
    }

    /// <summary>The row for <paramref name="name"/>, or null when the game has no such action.</summary>
    public GameAction? Find(string name) => actions.FirstOrDefault(a => a.Name == name);

    [GeneratedRegex(@"^[a-z][a-z0-9]*(-[a-z0-9]+)*\z")]
    private static partial Regex KebabCase();
}
