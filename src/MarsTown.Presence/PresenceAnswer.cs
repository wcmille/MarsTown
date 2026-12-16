using System.Text.Json.Nodes;
using MarsTown.Store;

namespace MarsTown.Presence;

/// <summary>What "is anyone on this?" asks about (contracts/presence-library.md).</summary>
public enum OnWhat
{
    Feature,
    Worktree,
}

/// <summary>One agent on the feature or in the worktree, from a live report (data-model.md <c>PresenceAnswer.rows</c>).</summary>
public sealed record PresenceAnswerRow(string Agent, string WorktreePath, string Branch, DateTimeOffset Since, DateTimeOffset LastReportAt)
{
    public JsonObject ToJson() => new()
    {
        ["agent"] = Agent,
        ["worktree_path"] = WorktreePath,
        ["branch"] = Branch,
        ["since"] = ColonyStore.FormatTime(Since),
        ["last_report_at"] = ColonyStore.FormatTime(LastReportAt),
    };
}

/// <summary>The answer to "is anyone on this feature or worktree?" (FR-008, data-model.md <c>PresenceAnswer</c>).</summary>
public sealed record PresenceAnswer(string Answer, IReadOnlyList<PresenceAnswerRow> Rows)
{
    public const string Nobody = "nobody";
    public const string OnIt = "on it";

    public JsonObject ToJson() => new()
    {
        ["answer"] = Answer,
        ["rows"] = new JsonArray([.. Rows.Select(r => r.ToJson())]),
    };
}
