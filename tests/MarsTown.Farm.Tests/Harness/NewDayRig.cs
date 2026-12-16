using System.Text.Json;
using MarsTown.Farm.Days;
using MarsTown.Farm.Plots;
using MarsTown.Farm.Sols;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Farm.Tests.Harness;

/// <summary>
/// Start new day with every port faked, in a temp folder that is not a git repository: the report folder is
/// <c>dev_tools</c>, files named in the report exist unless removed, and one log records the order of the steps.
/// </summary>
public sealed class NewDayRig : IDisposable
{
    public NewDayRig()
    {
        Root = Path.Combine(Path.GetTempPath(), "marstown-tests", "day-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
        Report = new FakeReportFolder(Path.Combine(Root, FarmSettings.ReportFolder));
        CodeMetrics = new FakeCodeMetricsRunner(Log);
        Tests = new FakeFastTestRunner(Log);
        Events = new FakeGameEvents(Log);
        Reader = new RecordingReader(Log);
    }

    public string Root { get; }

    public List<string> Log { get; } = [];

    public FakeReportFolder Report { get; }

    public FakeCodeMetricsRunner CodeMetrics { get; }

    public FakeFastTestRunner Tests { get; }

    public FakePermissionGate Gate { get; } = new();

    public FakeColonySource Colony { get; } = new();

    public FakeGameEvents Events { get; }

    public RecordingReader Reader { get; }

    public TestClock Clock { get; } = new();

    /// <summary>Feature 009's tracked tests; set before the first use of <see cref="Day"/>.</summary>
    public ITrackedTests? Tracked { get; set; }

    /// <summary>Feature 009's lost alien closer; set before the first use of <see cref="Day"/>.</summary>
    public ILostAlienCloser? Closer { get; set; }

    /// <summary>Report files that are gone from the repo.</summary>
    public HashSet<string> Gone { get; } = new(StringComparer.Ordinal);

    private NewDay? day;

    public NewDay Day => day ??= new NewDay(
        Root,
        new NewDayPorts(CodeMetrics, Reader, Tests, Gate, Colony, Events, Clock) { Tracked = Tracked, Closer = Closer },
        new PlotRect(0, 0, 300, 200),
        p => !Gone.Contains(p));

    /// <summary>Writes an initial report with files A and B.</summary>
    public NewDayRig WithReport()
    {
        Report.File("src/A.cs", cx: 40, line: 90).File("src/B.cs", cx: 10, line: 30);
        Report.Write();
        return this;
    }

    /// <summary>Puts snapshot files for these sols in the snapshot folder.</summary>
    public NewDayRig WithSnapshots(params int[] sols)
    {
        Directory.CreateDirectory(SnapshotStore.Folder(Root));
        foreach (var sol in sols)
        {
            File.WriteAllText(Path.Combine(SnapshotStore.Folder(Root), SnapshotStore.FileName(sol)), "{}");
        }

        return this;
    }

    public Task<NewDayOutcome> Commander() => Day.StartAsync("commander", CancellationToken.None);

    public string SnapshotPath(int sol) => Path.Combine(SnapshotStore.Folder(Root), SnapshotStore.FileName(sol));

    public JsonDocument ReadSnapshot(int sol) => JsonDocument.Parse(File.ReadAllText(SnapshotPath(sol)));

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
            // Cleaned with the temp folder later.
        }
    }
}
