using MarsTown.Store;

namespace MarsTown.Projects.Provisioning;

/// <summary>Finds a folder's repository: the only process provisioning starts is the store's <c>git rev-parse</c> (US5 sc.7).</summary>
public interface IRepositoryProbe
{
    /// <summary>The repository of the folder, or null when it is not in one.</summary>
    RepositoryInfo? Locate(string folder);
}

/// <summary>The colony database of a repository (P9), through the store's own code.</summary>
public interface IStoreProvisioner
{
    DatabaseSchema Schema(RepositoryInfo repository);

    /// <summary>Creates the database, or migrates an older one (<see cref="ColonyStore.EnsureDatabase"/>).</summary>
    void Ensure(RepositoryInfo repository);

    bool HasEvents(RepositoryInfo repository);

    /// <summary>Deletes <c>colony.db</c> and its <c>-wal</c> and <c>-shm</c> files.</summary>
    void Delete(RepositoryInfo repository);
}

/// <summary>The real probe: <see cref="RepositoryLocator"/>.</summary>
public sealed class GitRepositoryProbe : IRepositoryProbe
{
    public RepositoryInfo? Locate(string folder)
    {
        try
        {
            return RepositoryLocator.Locate(folder);
        }
        catch (RepositoryNotFoundException)
        {
            return null;
        }
    }
}

/// <summary>The real store: <see cref="ColonyStore"/>.</summary>
public sealed class ColonyStoreProvisioner(IClock clock) : IStoreProvisioner
{
    public DatabaseSchema Schema(RepositoryInfo repository) => new ColonyStore(repository, clock).SchemaOnDisk();

    public void Ensure(RepositoryInfo repository) => new ColonyStore(repository, clock).EnsureDatabase();

    public bool HasEvents(RepositoryInfo repository) =>
        File.Exists(repository.DatabasePath) && new ColonyStore(repository, clock).History(new HistoryFilter()).Rows.Count > 0;

    public void Delete(RepositoryInfo repository)
    {
        foreach (var suffix in new[] { "-wal", "-shm", string.Empty })
        {
            File.Delete(repository.DatabasePath + suffix);
        }
    }
}
