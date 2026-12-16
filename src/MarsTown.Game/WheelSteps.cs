namespace MarsTown.Game;

/// <summary>Turns the mouse wheel's running total into whole steps of 120 units each, keeping the remainder for the next call.</summary>
public sealed class WheelSteps
{
    public const int Unit = 120;

    private int taken;

    /// <summary>The whole steps since the last call, given the wheel's running total.</summary>
    public int Take(int total)
    {
        var steps = (total - taken) / Unit;
        taken += steps * Unit;
        return steps;
    }
}
