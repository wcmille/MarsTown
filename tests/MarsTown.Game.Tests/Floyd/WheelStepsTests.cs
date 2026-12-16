namespace MarsTown.Game.Tests.Floyd;

public sealed class WheelStepsTests
{
    [Fact]
    public void Small_wheel_moves_add_up_to_a_step()
    {
        var wheel = new WheelSteps();

        Assert.Equal(0, wheel.Take(60));
        Assert.Equal(1, wheel.Take(120));
    }
}
