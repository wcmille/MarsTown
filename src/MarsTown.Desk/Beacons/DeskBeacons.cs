namespace MarsTown.Desk.Beacons;

/// <summary>The desk's initial beacon kinds (FR-002): Draft specs, questions, merge decisions, in that order.</summary>
public static class DeskBeacons
{
    public static BeaconRegistry Default()
    {
        var registry = new BeaconRegistry();
        registry.Register(new DraftSpecBeacon());
        registry.Register(new QuestionBeacon());
        registry.Register(new MergeBeacon());
        return registry;
    }
}
