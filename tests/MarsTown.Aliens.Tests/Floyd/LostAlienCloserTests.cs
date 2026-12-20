using MarsTown.Aliens.Tests.Harness;

namespace MarsTown.Aliens.Tests.Floyd;

public sealed class LostAlienCloserTests : IDisposable
{
    private readonly AlienStore s = new();

    public void Dispose() => s.Dispose();

    [Fact]
    public void Unreadable_game_run_does_not_close_open_aliens_as_lost()
    {
        s.Report(Reports.BugFound(new Bug("B1")));
        s.Report(Reports.GameUnreadable(1));

        var closed = new LostAlienCloser(s.Store(), s.Clock).Close();

        Assert.Empty(closed);
        var alien = Assert.Single(AlienProjector.Project(StoreEventReader.Read(s.Store())).Aliens);
        Assert.Equal(AlienState.Open, alien.State);
    }
}
