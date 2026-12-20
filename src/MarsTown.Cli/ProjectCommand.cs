using System.Text.Json.Nodes;
using MarsTown.Colony;
using MarsTown.Projects;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Settings;
using MarsTown.Store;

namespace MarsTown.Cli;

/// <summary>What <c>marstown project</c> works with; tests give their own settings, file system and store.</summary>
public sealed record ProjectEnvironment(IProjectFileSystem FileSystem, ISettingsStore Settings, string CliPath, IRepositoryProbe Probe, IStoreProvisioner Store)
{
    /// <summary>This machine: the disk, %LOCALAPPDATA%\MarsTown\settings.json, this program's own path, git and the colony store.</summary>
    public static ProjectEnvironment ForMachine(IClock clock) => new(
        PhysicalProjectFileSystem.Instance,
        SettingsStore.ForMachine(PhysicalProjectFileSystem.Instance),
        typeof(ProjectCommand).Assembly.Location,
        new GitRepositoryProbe(),
        new ColonyStoreProvisioner(clock));
}

/// <summary>
/// <c>marstown project provision &lt;folder&gt; [--check] [--json]</c> (016 FR-030, FR-031): one result line per item,
/// exit 0 with no failed item, 1 when an item failed, 2 when the folder is unusable.
/// <c>marstown project uninstall [&lt;folder&gt;] [--remove-store] [--force]</c> (FR-029): the report as JSON, exit 0
/// when everything was removed, 1 when items were kept, 2 when it refused.
/// </summary>
public static class ProjectCommand
{
    private const string Usage = "use 'project provision <folder> [--check] [--json]' or 'project uninstall [<folder>] [--remove-store] [--force]'";

    public static int Run(IReadOnlyList<string> args, TextReader stdin, TextWriter stdout, string currentDirectory, IClock clock, ProjectEnvironment environment) =>
        args.FirstOrDefault() switch
        {
            "provision" => Provision(Arguments.Parse(args.Skip(1), ["--check", "--json"]), stdout, currentDirectory, clock, environment),
            "uninstall" => Uninstall(Arguments.Parse(args.Skip(1), ["--remove-store", "--force"]), stdin, stdout, currentDirectory, clock, environment),
            _ => throw new StoreException($"unknown project subcommand; {Usage}"),
        };

    private static int Provision(Arguments args, TextWriter stdout, string currentDirectory, IClock clock, ProjectEnvironment environment)
    {
        var folder = args.Folder(currentDirectory, required: true);
        var json = args.Has("--json");
        var provisioner = new ProjectProvisioner(clock);
        ProvisioningPlan plan;
        try
        {
            plan = provisioner.Plan(folder, environment.FileSystem, environment.Probe, environment.Store);
        }
        catch (ProjectNotUsableException e)
        {
            WriteError(stdout, json, e.Message);
            return MarsTownCommand.Error;
        }

        if (args.Has("--check"))
        {
            Write(stdout, json, folder, ok: true, plan.Items, [], check: true);
            return MarsTownCommand.Ok;
        }

        RecordCli(environment);
        var report = provisioner.Apply(plan, environment.FileSystem, environment.Store);
        if (report.Ok)
        {
            GameStatusSync.Run(folder, clock);
        }

        Write(stdout, json, folder, report.Ok, report.Items, report.LeftBehind, check: false);
        return report.Ok ? MarsTownCommand.Ok : MarsTownCommand.Rejected;
    }

    private static int Uninstall(Arguments args, TextReader stdin, TextWriter stdout, string currentDirectory, IClock clock, ProjectEnvironment environment)
    {
        var folder = args.Folder(currentDirectory, required: false);
        if (!args.Has("--force") && environment.Settings.Read().Settings.Project is { } remembered && SamePath(remembered, folder))
        {
            WriteError(stdout, json: true, $"'{folder}' is the project MarsTown remembers; close it in MarsTown or use --force");
            return MarsTownCommand.Error;
        }

        var removeStore = args.Has("--remove-store");
        var provisioner = new ProjectProvisioner(clock);
        var plan = provisioner.PlanUninstall(folder, environment.FileSystem, environment.Probe);
        var confirmed = removeStore && plan.Refusal is null && plan.Repository is not null
            && string.Equals(stdin.ReadLine()?.Trim(), "yes", StringComparison.OrdinalIgnoreCase);
        var report = provisioner.Uninstall(plan, environment.FileSystem, removeStore, confirmed, environment.Store);
        stdout.WriteLine(new JsonObject
        {
            ["project"] = folder,
            ["ok"] = report.Ok,
            ["message"] = report.Message,
            ["items"] = new JsonArray([.. report.Items.Select(i => (JsonNode)new JsonObject { ["action"] = i.Action.ToString(), ["id"] = i.Id, ["path"] = i.Path })]),
            ["leftBehind"] = new JsonArray([.. report.LeftBehind.Select(p => (JsonNode)p)]),
            ["storeRemoved"] = report.StoreRemoved,
        }.ToJsonString());
        return plan.Refusal is not null ? MarsTownCommand.Error : report.Ok ? MarsTownCommand.Ok : MarsTownCommand.Rejected;
    }

    /// <summary>Records this program's path as <c>cli</c> for the report shim (D5), only when the settings are missing or valid and it differs.</summary>
    private static void RecordCli(ProjectEnvironment environment)
    {
        var read = environment.Settings.Read();
        if (read.State is SettingsState.Missing or SettingsState.Valid && !SamePath(read.Settings.Cli ?? string.Empty, environment.CliPath))
        {
            environment.Settings.Write(read.Settings with { Cli = environment.CliPath });
        }
    }

    private static bool SamePath(string a, string b)
    {
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b))
        {
            return false;
        }

        try
        {
            return string.Equals(
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)),
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)),
                StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    private static void Write(TextWriter stdout, bool json, string folder, bool ok, IReadOnlyList<ProvisioningItem> items, IReadOnlyList<string> leftBehind, bool check)
    {
        if (!json)
        {
            foreach (var item in items)
            {
                stdout.WriteLine(item.Line(plan: check));
            }

            foreach (var path in leftBehind)
            {
                stdout.WriteLine($"left-behind {path}");
            }

            return;
        }

        stdout.WriteLine(new JsonObject
        {
            ["project"] = folder,
            ["ok"] = ok,
            ["items"] = new JsonArray([.. items.Select(i => (JsonNode)new JsonObject
            {
                ["result"] = check ? i.PlanResult : i.Result,
                ["id"] = i.Id,
                ["path"] = i.Target,
                ["detail"] = i.Detail,
            })]),
            ["leftBehind"] = new JsonArray([.. leftBehind.Select(p => (JsonNode)p)]),
        }.ToJsonString());
    }

    private static void WriteError(TextWriter stdout, bool json, string message) =>
        stdout.WriteLine(json ? new JsonObject { ["status"] = "error", ["message"] = message }.ToJsonString() : $"error {message}");

    /// <summary>One optional folder and flags.</summary>
    private sealed class Arguments
    {
        private readonly HashSet<string> flags = new(StringComparer.Ordinal);
        private string? folder;

        public static Arguments Parse(IEnumerable<string> args, IReadOnlyCollection<string> allowed)
        {
            var parsed = new Arguments();
            foreach (var arg in args)
            {
                if (allowed.Contains(arg))
                {
                    parsed.flags.Add(arg);
                }
                else if (arg.StartsWith("--", StringComparison.Ordinal) || parsed.folder is not null)
                {
                    throw new StoreException($"unknown argument '{arg}'; {Usage}");
                }
                else
                {
                    parsed.folder = arg;
                }
            }

            return parsed;
        }

        public bool Has(string flag) => flags.Contains(flag);

        public string Folder(string currentDirectory, bool required)
        {
            if (folder is null)
            {
                return required ? throw new StoreException($"the folder is missing; {Usage}") : RepositoryLocator.NormalizePath(currentDirectory);
            }

            if (string.IsNullOrWhiteSpace(folder))
            {
                throw new StoreException($"the folder is empty; {Usage}");
            }

            try
            {
                return RepositoryLocator.NormalizePath(Path.Combine(currentDirectory, folder));
            }
            catch (Exception e) when (e is ArgumentException or NotSupportedException)
            {
                throw new StoreException($"the folder is not a valid path: {e.Message}; {Usage}", e);
            }
        }
    }
}
