namespace MarsTown.Game.Tests;

/// <summary>When the session reads the colony (FR-001, performance G1), apart from the session's scene.</summary>
public sealed class ReadScheduleTests
{
    private static readonly TimeSpan Every = TimeSpan.FromSeconds(2);

    [Fact]
    public void The_first_update_reads_and_the_next_read_is_due_one_interval_after_it_began()
    {
        var schedule = new ReadSchedule<int>(Every);

        Assert.True(schedule.BeginIfDue(TimeSpan.Zero, focused: false));
        Assert.False(schedule.BeginIfDue(TimeSpan.FromSeconds(1.999), focused: false));
        Assert.True(schedule.BeginIfDue(Every, focused: false));
    }

    [Fact]
    public void A_focus_reads_at_once_and_only_once()
    {
        var schedule = new ReadSchedule<int>(Every);
        schedule.BeginIfDue(TimeSpan.Zero, focused: false);

        Assert.True(schedule.BeginIfDue(TimeSpan.FromSeconds(0.5), focused: true));
        Assert.False(schedule.BeginIfDue(TimeSpan.FromSeconds(0.6), focused: false));
        Assert.True(schedule.BeginIfDue(TimeSpan.FromSeconds(2.5), focused: false));
    }

    [Fact]
    public void Nothing_is_due_while_a_read_is_in_flight_and_a_focus_meanwhile_is_kept_for_after()
    {
        var work = new HeldWork();
        var schedule = new ReadSchedule<int>(Every) { Work = work };
        schedule.BeginIfDue(TimeSpan.Zero, focused: false);
        schedule.Run(() => 7);

        Assert.False(schedule.BeginIfDue(TimeSpan.FromSeconds(5), focused: true));
        Assert.False(schedule.TryTake(out _));

        work.Finish();
        Assert.True(schedule.TryTake(out var read));
        Assert.Equal(7, read);
        Assert.False(schedule.TryTake(out _));
        Assert.True(schedule.BeginIfDue(TimeSpan.FromSeconds(5.1), focused: false));
    }

    [Fact]
    public void A_failed_read_throws_when_it_is_taken()
    {
        var work = new HeldWork();
        var schedule = new ReadSchedule<int>(Every) { Work = work };
        schedule.Run(() => throw new IOException("gone"));
        work.Finish();

        Assert.Throws<IOException>(() => schedule.TryTake(out _));
    }
}
