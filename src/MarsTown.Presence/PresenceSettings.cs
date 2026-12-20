using System.Globalization;
using MarsTown.Store;
using Microsoft.Data.Sqlite;

namespace MarsTown.Presence;

/// <summary>
/// The presence times: report expiry (<c>settings.expiry_minutes</c>, 002) and the walk home (the optional
/// <c>settings.walk_seconds</c>, default 10; research R4). <see cref="ColonyStore"/> has no settings query, so the
/// table is read here on a read-only connection.
/// </summary>
public sealed record PresenceSettings(TimeSpan Expiry, TimeSpan Walk)
{
    public static readonly TimeSpan DefaultExpiry = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan DefaultWalk = TimeSpan.FromSeconds(10);

    /// <summary>The settings of <paramref name="store"/>; the defaults when it has no database yet.</summary>
    public static PresenceSettings Read(ColonyStore store)
    {
        var path = store.Repository.DatabasePath;
        if (!File.Exists(path))
        {
            return new PresenceSettings(DefaultExpiry, DefaultWalk);
        }

        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
        }.ToString());
        connection.Open();
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT key, value FROM settings WHERE key IN ('expiry_minutes', 'walk_seconds');";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                values[reader.GetString(0)] = reader.GetString(1);
            }
        }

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
