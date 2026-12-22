namespace MarsTown.Game.Tests;

/// <summary>A runner that holds the work until the test finishes it, standing in for a background task without threads or time.</summary>
public sealed class HeldWork : IWorkRunner
{
    private readonly List<Action> held = [];

    /// <summary>How many pieces of work were started and not yet finished.</summary>
    public int Waiting => held.Count;

    public Task<T> Run<T>(Func<T> work)
    {
        var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        held.Add(() =>
        {
            try
            {
                done.SetResult(work());
            }
            catch (Exception e)
            {
                done.SetException(e);
            }
        });
        return done.Task;
    }

    /// <summary>Runs the held work, oldest first.</summary>
    public void Finish()
    {
        var work = held.ToList();
        held.Clear();
        work.ForEach(w => w());
    }
}
