namespace MarsTown.Game;

/// <summary>
/// Runs the game's slow work: the colony read (git, the store, the disk) and a project switch. The game thread starts
/// it and later picks up the finished result, so a frame never waits on it (performance).
/// </summary>
public interface IWorkRunner
{
    Task<T> Run<T>(Func<T> work);
}

/// <summary>Runs the work at once on the calling thread: the default, so tests stay deterministic.</summary>
public sealed class InlineWork : IWorkRunner
{
    public static readonly InlineWork Instance = new();

    private InlineWork()
    {
    }

    public Task<T> Run<T>(Func<T> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        return Task.FromResult(work());
    }
}

/// <summary>Runs the work on a thread-pool task, off the window's game thread.</summary>
public sealed class BackgroundWork : IWorkRunner
{
    public static readonly BackgroundWork Instance = new();

    private BackgroundWork()
    {
    }

    public Task<T> Run<T>(Func<T> work) => Task.Run(work);
}
