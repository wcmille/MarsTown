using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using MarsTown.Carol.Git;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Carol.Tests.Doubles;

/// <summary>One item as the double lists it.</summary>
public sealed record ListedItem(string Kind, string Name, string Class, string Reason);

/// <summary>
/// Test code only: plays Carol on a fixture repository. It lists the trash from real git facts (research R2) with
/// the fingerprint of research R4, and sweeps with real <c>git worktree remove</c> and <c>git branch -d</c>, writing
/// the events of contracts/carol-events.md. Its item rule and fingerprint are written here apart from the library's,
/// so the scenario tests check one against the other. The game itself never does any of this (FR-008).
/// </summary>
public sealed class CarolDouble(FixtureRepo repo, IClock clock)
{
    private readonly HashSet<string> failOn = new(StringComparer.Ordinal);

    public ColonyStore Store => new(RepositoryLocator.Locate(repo.MainPath), clock);

    /// <summary>Makes the next sweep fail on <paramref name="name"/>, as a removal git refused would.</summary>
    public void FailOn(string name) => failOn.Add(name);

    /// <summary>The trash items of research R2 with their heads, from the double's own reading of git.</summary>
    public IReadOnlyList<(string Kind, string Name, string Head, string? Branch, string? Path)> Items()
    {
        var facts = GitFacts.Read(repo.MainPath);
        var linked = facts.Linked.Where(w => !IsAntigravity(w.Path)).ToList();
        var checkedOut = facts.Linked.Select(w => w.Branch).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var items = linked
            .Select(w => (Kind: "worktree", Name: System.IO.Path.GetFileName(w.Path), Head: w.Head ?? string.Empty, w.Branch, Path: (string?)w.Path))
            .OrderBy(i => i.Name, StringComparer.Ordinal)
            .ToList();
        items.AddRange(facts.Branches
            .Where(b => b.Name != facts.DefaultBranch && !checkedOut.Contains(b.Name))
            .OrderBy(b => b.Name, StringComparer.Ordinal)
            .Select(b => (Kind: "branch", b.Name, Head: b.Tip, Branch: (string?)null, Path: (string?)null)));
        return items;
    }

    /// <summary>The fingerprint of research R4: SHA-256 hex of the sorted <c>kind|name|head</c> lines.</summary>
    public string Fingerprint()
    {
        var lines = Items().Select(i => $"{i.Kind}|{i.Name}|{i.Head}").Order(StringComparer.Ordinal);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines))));
    }

    /// <summary>Lists every item as Carol would: merged and clean is remove, locked is keep, the rest ask.</summary>
    public long MakeList()
    {
        var facts = GitFacts.Read(repo.MainPath);
        var lockedBy = facts.Linked.ToDictionary(w => System.IO.Path.GetFileName(w.Path), w => w.Locked, StringComparer.Ordinal);
        return MakeList([.. Items().Select(i => Classify(facts, i, lockedBy))]);
    }

    /// <summary>Writes a list with the given classes and the current fingerprint; returns the list id.</summary>
    public long MakeList(params ListedItem[] items) => MakeList(Fingerprint(), items);

    /// <summary>Writes a list with an explicit fingerprint (a stale or wrong one in tests).</summary>
    public long MakeList(string fingerprint, params ListedItem[] items)
    {
        var detail = new JsonObject
        {
            ["type"] = CarolEvents.ListType,
            ["fingerprint"] = fingerprint,
            ["items"] = new JsonArray([.. items.Select(i => (JsonNode)new JsonObject { ["kind"] = i.Kind, ["name"] = i.Name, ["class"] = i.Class, ["reason"] = i.Reason })]),
        };
        return Write(Report("decision", "list ready", detail));
    }

    public long StartSweep(long listId) =>
        Write(Report("started", "sweeping", new JsonObject { ["type"] = CarolEvents.SweepType, ["list_id"] = listId }));

    /// <summary>Removes the list's remove items that still exist, then writes the <c>done</c> sweep event.</summary>
    public (IReadOnlyList<string> Removed, IReadOnlyList<string> Failed) Sweep(long listId)
    {
        var list = Store.History(new HistoryFilter { Agent = CarolEvents.Carol, Kind = "decision" }).Rows
            .Single(r => r["event_id"]!.GetValue<long>() == listId);
        var removeNames = list["detail"]!["items"]!.AsArray()
            .Where(i => i!["class"]!.GetValue<string>() == "remove")
            .Select(i => (Kind: i!["kind"]!.GetValue<string>(), Name: i["name"]!.GetValue<string>()))
            .ToList();
        var current = Items();
        var facts = GitFacts.Read(repo.MainPath);
        var lockedBy = facts.Linked.ToDictionary(w => System.IO.Path.GetFileName(w.Path), w => w.Locked, StringComparer.Ordinal);
        var removed = new List<string>();
        var failed = new JsonArray();
        foreach (var (kind, name) in removeNames)
        {
            var item = current.FirstOrDefault(c => c.Kind == kind && c.Name == name);
            if (item.Name is null)
            {
                continue; // gone by hand before the sweep: not claimed
            }

            if (failOn.Contains(name))
            {
                failed.Add(new JsonObject { ["name"] = name, ["reason"] = "git refused the removal" });
                continue;
            }

            // Carol rechecks each item just before removing it (research R4) and keeps what is no longer safe.
            if (Classify(facts, item, lockedBy) is { Class: not "remove" } recheck)
            {
                failed.Add(new JsonObject { ["name"] = name, ["reason"] = "not safe to remove: " + recheck.Reason });
                continue;
            }

            if (kind == "worktree")
            {
                Write(repo.MainPath, "worktree", "remove", item.Path!);
                if (item.Branch is not null)
                {
                    Write(repo.MainPath, "branch", "-d", item.Branch);
                }
            }
            else
            {
                Write(repo.MainPath, "branch", "-d", name);
            }

            removed.Add(name);
        }

        Write(Report("done", "sweep finished", new JsonObject
        {
            ["type"] = CarolEvents.SweepType,
            ["list_id"] = listId,
            ["removed"] = new JsonArray([.. removed.Select(n => (JsonNode)JsonValue.Create(n))]),
            ["failed"] = failed,
        }));
        return (removed, [.. failed.Select(f => f!["name"]!.GetValue<string>())]);
    }

    private static ListedItem Classify(RepoFacts facts, (string Kind, string Name, string Head, string? Branch, string? Path) item, Dictionary<string, string?> lockedBy)
    {
        if (item.Kind == "worktree" && lockedBy.GetValueOrDefault(item.Name) is { } locked)
        {
            return new ListedItem(item.Kind, item.Name, "keep", "locked: " + locked);
        }

        var main = facts.MainCheckout!;
        var commits = GitFacts.IsInDefault(main, facts.DefaultBranch!, item.Head) ? [] : GitFacts.UnmergedCommits(main, facts.DefaultBranch!, item.Head);
        var dirty = item.Path is { } path && Directory.Exists(path) ? GitFacts.DirtyFiles(path) : [];
        return commits.Count > 0
            ? new ListedItem(item.Kind, item.Name, "ask", $"{commits.Count} commits not in main: {string.Join("; ", commits)}")
            : dirty.Count > 0
                ? new ListedItem(item.Kind, item.Name, "ask", $"uncommitted files: {string.Join(", ", dirty)}")
                : new ListedItem(item.Kind, item.Name, "remove", "merged, clean");
    }

    /// <summary>Carol's own git writes: past the shim to the real git when one is installed (T039), so only the game's calls are checked.</summary>
    private static void Write(string folder, params string[] args)
    {
        var psi = new System.Diagnostics.ProcessStartInfo(Environment.GetEnvironmentVariable(GitShim.RealGitVariable) ?? "git")
        {
            WorkingDirectory = folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        using var process = System.Diagnostics.Process.Start(psi)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        _ = stdout.Result;
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"git {string.Join(' ', args)} failed: {stderr}");
        }
    }

    private static bool IsAntigravity(string path) =>
        path.Replace('\\', '/').Contains("/.gemini/antigravity/", StringComparison.OrdinalIgnoreCase);

    private static string Report(string kind, string message, JsonObject detail) => new JsonObject
    {
        ["template_version"] = 2,
        ["actor"] = "agent",
        ["agent"] = CarolEvents.Carol,
        ["kind"] = kind,
        ["place_type"] = CarolEvents.PlaceType,
        ["message"] = message,
        ["detail"] = detail,
    }.ToJsonString();

    private long Write(string report) => Store.Report(report) switch
    {
        ReportStored stored => stored.EventId,
        ReportRejected rejected => throw new InvalidOperationException("the store rejected Carol's report: " + rejected.ToJson().ToJsonString()),
        _ => throw new InvalidOperationException("unexpected report result"),
    };
}
