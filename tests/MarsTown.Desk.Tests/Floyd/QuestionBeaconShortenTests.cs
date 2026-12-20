using MarsTown.Desk.Beacons;

namespace MarsTown.Desk.Tests.Floyd;

public sealed class QuestionBeaconShortenTests
{
    [Fact]
    public void Shorten_does_not_split_a_surrogate_pair()
    {
        var input = new string('a', QuestionBeacon.MaxSubject - 4) + "\U0001F680" + "abc";

        var shortened = QuestionBeacon.Shorten(input);

        Assert.Equal(new string('a', QuestionBeacon.MaxSubject - 4) + "...", shortened);
        Assert.False(char.IsHighSurrogate(shortened[^4]));
    }
}
