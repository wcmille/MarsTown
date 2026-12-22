using System.Globalization;
using MarsTown.Store;

namespace MarsTown.Presence;

/// <summary>
/// The presence times: report expiry (<c>settings.expiry_minutes</c>, 002) and the walk home (the optional
/// <c>settings.walk_seconds</c>, default 10; research R4), read through the store's
/// <see cref="StoreReads.Settings"/>.
/// </summary>
public sealed record PresenceSettings(TimeSpan Expiry, TimeSpan Walk)
{
    public static readonly TimeSpan DefaultExpiry = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan DefaultWalk = TimeSpan.FromSeconds(10);

    /// <summary>The settings of <paramref name="store"/>; the defaults when it has no database yet.</summary>
    public static PresenceSettings Read(ColonyStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        return store.ReadTogether(reads => Read(reads));
    }

    /// <summary>The settings among <paramref name="reads"/>; the defaults for those not set.</summary>
    public static PresenceSettings Read(StoreReads reads)
    {
        ArgumentNullException.ThrowIfNull(reads);
        var values = reads.Settings("expiry_minutes", "walk_seconds");
        var expiry = values.TryGetValue("expiry_minutes", out var minutes)
            ? TimeSpan.FromMinutes(Number("expiry_minutes", minutes, allowZero: false, TimeSpan.MaxValue.TotalMinutes))
            : DefaultExpiry;
        var walk = values.TryGetValue("walk_seconds", out var seconds)
            ? TimeSpan.FromSeconds(Number("walk_seconds", seconds, allowZero: true, TimeSpan.MaxValue.TotalSeconds))
            : DefaultWalk;
        return new PresenceSettings(expiry, walk);
    }

    private static double Number(string key, string value, bool allowZero, double max) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
        && double.IsFinite(number) && (number > 0 || (allowZero && number == 0)) && number < max
            ? number
            : throw new StoreException($"settings.{key} is not a {(allowZero ? "non-negative" : "positive")} number: '{value}'");
}
