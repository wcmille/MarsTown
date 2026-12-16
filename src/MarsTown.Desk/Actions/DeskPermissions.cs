using MarsTown.Colony.Permissions;

namespace MarsTown.Desk;

/// <summary>The desk's rows in 003's one permission table (research R8).</summary>
public static class DeskPermissions
{
    public const string MarkPlanned = PermissionTable.MarkPlanned;
    public const string BackToDraft = "back-to-draft";
    public const string AnswerQuestion = "answer-question";
    public const string ApproveMerge = PermissionTable.ApproveMerge;
    public const string RejectMerge = "reject-merge";
    public const string DeferMerge = "defer-merge";
    public const string AskQuestion = "ask-question";

    /// <summary>The desk's actions that only the commander may take.</summary>
    public static IReadOnlyList<string> CommanderOnly { get; } = [MarkPlanned, BackToDraft, AnswerQuestion, ApproveMerge, RejectMerge, DeferMerge];

    /// <summary>Every desk action, each one row of the table.</summary>
    public static IReadOnlyList<string> All { get; } = [.. CommanderOnly, AskQuestion];

    private const string Owner = "feature 6";
    private const string CommanderMay = "only the commander may";

    /// <summary>
    /// Adds the desk's rows that 003's default table does not hold (<c>mark-planned</c> and <c>approve-merge</c> are
    /// built in) and returns the table. Each row is added once; registering twice is refused by the table.
    /// </summary>
    public static PermissionTable Register(PermissionTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        table.Register(BackToDraft, [Actor.Commander], Owner, $"{CommanderMay} move a spec back to Draft");
        table.Register(AnswerQuestion, [Actor.Commander], Owner, $"{CommanderMay} answer a question");
        table.Register(RejectMerge, [Actor.Commander], Owner, $"{CommanderMay} reject a merge");
        table.Register(DeferMerge, [Actor.Commander], Owner, $"{CommanderMay} defer a merge");
        table.Register(AskQuestion, [Actor.Commander, Actor.Agent], Owner, "Watney does not ask the developer questions");
        return table;
    }
}
