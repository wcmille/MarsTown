using MarsTown.Projects.Provisioning;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Projects.Tests.Harness;

/// <summary>A project in a <see cref="MemoryFileSystem"/>: a git repository's top folder with <c>specs/</c>, a fake probe and a fake store.</summary>
public sealed class ProjectFixture
{
    public const string Project = @"C:\GitProjects\Alpha";

    public ProjectFixture()
    {
        Fs.AddDirectory(Project + @"\specs");
        Fs.AddFile(Project + @"\specs\001-a\spec.md", "# Feature Specification: A\n\n**Status**: Draft\n");
        Fs.AddFile(Project + @"\.git\HEAD", "ref: refs/heads/main\n");
    }

    public MemoryFileSystem Fs { get; } = new();

    public FakeProbe Probe { get; } = new(new RepositoryInfo(Project + @"\.git", Project, "main"));

    public FakeStore Store { get; } = new();

    public ProjectProvisioner Provisioner { get; } = new(new TestClock());

    /// <summary>The absolute path of a project-relative path written with forward slashes.</summary>
    public static string P(string relative) => Project + @"\" + relative.Replace('/', '\\');

    public ProvisioningPlan Plan() => Provisioner.Plan(Project, Fs, Probe, Store);

    public ProvisioningReport Apply() => Provisioner.Apply(Plan(), Fs, Store);

    /// <summary>Every file with its bytes and every folder, to compare a tree before and after.</summary>
    public (Dictionary<string, string> Files, HashSet<string> Folders) Snapshot() =>
        (Fs.Files.ToDictionary(f => f, f => Convert.ToBase64String(Fs.ReadAllBytesQuietly(f)), StringComparer.OrdinalIgnoreCase),
         new HashSet<string>(Fs.Directories, StringComparer.OrdinalIgnoreCase));

    public static void AssertSameTree((Dictionary<string, string> Files, HashSet<string> Folders) expected, (Dictionary<string, string> Files, HashSet<string> Folders) actual)
    {
        Assert.Equal(expected.Files.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase), actual.Files.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase));
        Assert.Equal(expected.Folders.Order(StringComparer.OrdinalIgnoreCase), actual.Folders.Order(StringComparer.OrdinalIgnoreCase));
    }
}

/// <summary>A probe that answers one repository for its top folder and counts its calls.</summary>
public sealed class FakeProbe(RepositoryInfo? repository) : IRepositoryProbe
{
    public RepositoryInfo? Repository { get; set; } = repository;

    public int Calls { get; private set; }

    public RepositoryInfo? Locate(string folder)
    {
        Calls++;
        return Repository;
    }
}

/// <summary>A store whose database state is a field; <see cref="FailEnsure"/> makes Ensure create the file and then throw.</summary>
public sealed class FakeStore : IStoreProvisioner
{
    public DatabaseSchema State { get; set; } = DatabaseSchema.Missing;

    public bool Events { get; set; }

    public bool FailEnsure { get; set; }

    public bool FailDelete { get; set; }

    public List<string> Calls { get; } = [];

    public DatabaseSchema Schema(RepositoryInfo repository) => State;

    public void Ensure(RepositoryInfo repository)
    {
        Calls.Add("ensure");
        if (FailEnsure)
        {
            if (State == DatabaseSchema.Missing)
            {
                State = DatabaseSchema.Older;
            }

            throw new StoreException("the colony database is locked by another writer; try again");
        }

        State = DatabaseSchema.Current;
    }

    public bool HasEvents(RepositoryInfo repository) => Events;

    public void Delete(RepositoryInfo repository)
    {
        Calls.Add("delete");
        if (FailDelete)
        {
            throw new IOException("the database file is in use");
        }

        State = DatabaseSchema.Missing;
    }
}
