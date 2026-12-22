using MarsTown.Colony.Sources;
using MarsTown.Desk.Beacons;
using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests.Floyd;

/// <summary>
/// The store's state costs a store query; one desk write asks it of every beacon kind and the notes, so the context
/// reads it once and keeps it.
/// </summary>
public sealed class StoreStateOnceTests : IDisposable
{
    private readonly DeskFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void One_desk_write_reads_the_store_state_once()
    {
        var reads = 0;
        var context = DeskContext.Open(fixture.Folder, fixture.Store) with
        {
            ReadState = store =>
            {
                reads++;
                return new StoreReader(store).State;
            },
        };

        DeskView.Write(DeskBeacons.Default(), context);

        Assert.Equal(1, reads);
    }
}
