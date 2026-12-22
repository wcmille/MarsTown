using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace MarsTown.Store;

/// <summary>The colony store of one repository: append reports, answer queries.</summary>
public sealed partial class ColonyStore(RepositoryInfo repository, IClock clock)
{
    public static readonly TimeSpan DefaultBusyTimeout = TimeSpan.FromSeconds(5);

    private const int SqliteBusy = 5;
    private const int SqliteLocked = 6;
    private const int SqliteCorrupt = 11;
    private const int SqliteConstraint = 19;
    private const int SqliteNotADatabase = 26;

    private long rowsRead;

    public RepositoryInfo Repository { get; } = repository;

    public IClock Clock { get; } = clock;

    /// <summary>How long a write waits for another writer before it fails (research R7).</summary>
    public TimeSpan BusyTimeout { get; init; } = DefaultBusyTimeout;

    private int readConnections;

    /// <summary>How many read-only connections this store has opened: each query opens one, <see cref="ReadTogether"/> one for all its reads.</summary>
    public int ReadConnections => Volatile.Read(ref readConnections);

    /// <summary>How many rows this store's queries have read, skipped rows included: what a read costs, for its callers' bounds.</summary>
    public long RowsRead => Interlocked.Read(ref rowsRead);

    /// <summary>The store's time format: UTC, ISO 8601, milliseconds (plan A7).</summary>
    public static string FormatTime(DateTimeOffset time) =>
        time.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    /// <summary>Appends a report as an event, with the caller's worktree, branch and the store's time.</summary>
    /// <exception cref="StoreException">The database cannot be created, is locked or is not a database.</exception>
    public ReportResult Report(string reportJson)
    {
        var validation = ReportValidator.Validate(reportJson);
        if (validation.Report is not { } report)
        {
            return new ReportRejected(validation.Reasons);
        }

        try
        {
            return Insert(report, reportJson);
        }
        catch (SqliteException e) when (e.SqliteErrorCode == SqliteConstraint)
        {
            // The database's own rules (for example its template_versions) refused what the validator passed.
            return new ReportRejected([ReasonOf(e)]);
        }
        catch (Exception e) when (IsWriteFailure(e))
        {
            throw WriteFailure(e);
        }
    }

    /// <summary>
    /// Creates the database at the current schema, or migrates an older one, and writes no event (016 FR-017).
    /// A database already current is left as it is.
    /// </summary>
    /// <exception cref="StoreException">The database cannot be created, is locked or is not a database.</exception>
    public void EnsureDatabase()
    {
        try
        {
            ColonyDatabase.OpenForWrite(Repository.DatabasePath, BusyTimeout).Dispose();
        }
        catch (Exception e) when (IsWriteFailure(e))
        {
            throw WriteFailure(e);
        }
    }

    /// <summary>Whether the database file exists and how its schema compares with this tool's; nothing is written.</summary>
    public DatabaseSchema SchemaOnDisk()
    {
        try
        {
            return ColonyDatabase.VersionOnDisk(Repository.DatabasePath, BusyTimeout) switch
            {
                null => DatabaseSchema.Missing,
                < ColonyDatabase.SchemaVersion and > 0 => DatabaseSchema.Older,
                ColonyDatabase.SchemaVersion => DatabaseSchema.Current,
                _ => DatabaseSchema.Unknown,
            };
        }
        catch (SqliteException)
        {
            return DatabaseSchema.Unknown;
        }
    }

    /// <summary>Where each agent is now: one row per agent with its latest event (FR-008).</summary>
    public QueryResult AgentsNow() => Read(HistoryQuery.AgentsNow);

    /// <summary>Is anyone on this feature? Null lists everyone on any feature (FR-011).</summary>
    public QueryResult OnFeature(string? feature) => Read(c => OnThisQuery.OnFeature(c, Clock, feature));

    /// <summary>Is anyone in this worktree? Null lists everyone in any worktree (FR-011).</summary>
    public QueryResult InWorktree(string? worktreePath) => Read(c => OnThisQuery.InWorktree(c, Clock, worktreePath));

    /// <summary>The latest recorded status of each spec; with <paramref name="status"/>, only specs in that status (FR-020).</summary>
    public QueryResult SpecStatus(string? status) => Read(c => SpecStatusQuery.Run(c, status));

    /// <summary>Desk questions with no answer; typed requests are never listed (contract 4.4).</summary>
    public QueryResult OpenQuestions() => Read(DeskQuery.OpenQuestions);

    /// <summary>Decision requests with no approve or reject, each flagged when its latest decision is a defer.</summary>
    public QueryResult PendingDecisions() => Read(DeskQuery.PendingDecisions);

    /// <summary>Every developer choice (decision shape 2), with whether it is actionable and acted on.</summary>
    public QueryResult Decisions() => Read(DeskQuery.Decisions);

    /// <summary>Approve and reject choices not acted on yet.</summary>
    public QueryResult PendingActions() => Read(DeskQuery.PendingActions);

    /// <summary>The latest state event (decision shape 5) per subject and agent.</summary>
    public QueryResult SubjectState() => Read(DeskQuery.SubjectState);

    /// <summary>The event history, oldest first (FR-010).</summary>
    public QueryResult History(HistoryFilter filter) => Read(c => HistoryQuery.History(c, filter));

    /// <summary>Runs several reads on one read-only connection (none when there is no database yet).</summary>
    /// <exception cref="StoreException">The database is locked, is not a database or cannot be read.</exception>
    public T ReadTogether<T>(Func<StoreReads, T> reads)
    {
        ArgumentNullException.ThrowIfNull(reads);
        return OnOneConnection(c => reads(new StoreReads(c, Clock, Counted)));
    }

    private ReportStored Insert(ValidReport report, string reportJson)
    {
        var recordedAt = FormatTime(Clock.UtcNow);
        using var connection = ColonyDatabase.OpenForWrite(Repository.DatabasePath, BusyTimeout);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO events (recorded_at, worktree_path, branch, template_version, actor, agent, kind,
                                feature, place_type, message, detail, report)
            VALUES ($recorded_at, $worktree_path, $branch, $template_version, $actor, $agent, $kind,
                    $feature, $place_type, $message, $detail, $report)
            RETURNING id;
            """;
        command.Parameters.AddWithValue("$recorded_at", recordedAt);
        command.Parameters.AddWithValue("$worktree_path", Repository.WorktreePath);
        command.Parameters.AddWithValue("$branch", Repository.Branch);
        command.Parameters.AddWithValue("$template_version", report.TemplateVersion);
        command.Parameters.AddWithValue("$actor", report.Actor);
        command.Parameters.AddWithValue("$agent", report.Agent);
        command.Parameters.AddWithValue("$kind", report.Kind);
        command.Parameters.AddWithValue("$feature", Nullable(report.Feature));
        command.Parameters.AddWithValue("$place_type", Nullable(report.PlaceType));
        command.Parameters.AddWithValue("$message", Nullable(report.Message));
        command.Parameters.AddWithValue("$detail", Nullable(report.DetailJson));
        command.Parameters.AddWithValue("$report", reportJson);
        var id = (long)command.ExecuteScalar()!;
        return new ReportStored(id, recordedAt);
    }

    /// <summary>Runs a query on a read-only connection, or on none when there is no database yet (plan A9).</summary>
    private QueryResult Read(Func<SqliteConnection?, QueryResult> query) => OnOneConnection(connection => Counted(query(connection)));

    /// <summary>Adds the rows <paramref name="result"/> read, skipped rows included, to <see cref="RowsRead"/>.</summary>
    private QueryResult Counted(QueryResult result)
    {
        Interlocked.Add(ref rowsRead, result.Rows.Count + result.Skipped.Count);
        return result;
    }

    /// <summary>Runs <paramref name="read"/> on one read-only connection, or on none when there is no database yet; SQLite's errors become the store's.</summary>
    private T OnOneConnection<T>(Func<SqliteConnection?, T> read)
    {
        try
        {
            using var connection = ColonyDatabase.OpenForRead(Repository.DatabasePath, BusyTimeout);
            if (connection is not null)
            {
                Interlocked.Increment(ref readConnections);
            }

            return read(connection);
        }
        catch (SqliteException e)
        {
            throw Translate(e);
        }
    }

    /// <summary>A write's failure the store reports as its own error: SQLite's, or the file system's while creating the database.</summary>
    private static bool IsWriteFailure(Exception e) => e is SqliteException or IOException or UnauthorizedAccessException;

    private StoreException WriteFailure(Exception e) => e is SqliteException sqlite
        ? Translate(sqlite)
        : new StoreException($"the colony database cannot be created: {e.Message}", e);

    private StoreException Translate(SqliteException e) => e.SqliteErrorCode switch
    {
        SqliteBusy or SqliteLocked => new StoreException("the colony database is locked by another writer; try again", e),
        SqliteCorrupt or SqliteNotADatabase => new StoreException($"the colony database is not a valid SQLite database: {Repository.DatabasePath}", e),
        _ => new StoreException($"colony database error: {e.Message}", e),
    };

    /// <summary>A trigger message "field: message" as a reason; other constraint messages name the whole report.</summary>
    private static Reason ReasonOf(SqliteException e)
    {
        var text = SqliteMessage().Match(e.Message) is { Success: true } m ? m.Groups[1].Value : e.Message;
        var colon = text.IndexOf(": ", StringComparison.Ordinal);
        return colon > 0 && !text[..colon].Contains(' ', StringComparison.Ordinal)
            ? new Reason(text[..colon], text[(colon + 2)..])
            : new Reason("$", text);
    }

    private static object Nullable(string? value) => value is null ? DBNull.Value : value;

    [GeneratedRegex(@"^SQLite Error \d+: '(.*)'\.$", RegexOptions.Singleline)]
    private static partial Regex SqliteMessage();
}
