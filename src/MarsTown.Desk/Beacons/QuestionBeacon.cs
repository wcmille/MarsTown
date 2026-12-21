namespace MarsTown.Desk.Beacons;

/// <summary>Open agent questions, from the store's <c>v_open_questions</c>. The text is data, shown as text (FR-012).</summary>
public sealed class QuestionBeacon : IBeaconKind
{
    /// <summary>The longest list line; longer questions are cut and end in "..." (spec edge case).</summary>
    public const int MaxSubject = 80;

    public string Name => "question";

    public string Label => "Questions from agents";

    public IReadOnlyList<BeaconItem> List(DeskContext context) =>
    [
        .. StoreRows.Of(context, store => store.OpenQuestions()).Select(r =>
        {
            var text = (string?)r["message"] ?? string.Empty;
            return new BeaconItem(StoreRows.Ref(r), Shorten(text), (string)r["agent"]!, (string)r["recorded_at"]!, false, text);
        }),
    ];

    /// <summary>One line of at most <see cref="MaxSubject"/> characters.</summary>
    public static string Shorten(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var line = text.ReplaceLineEndings(" ");
        if (line.Length <= MaxSubject)
        {
            return line;
        }

        var cut = MaxSubject - 3;
        if (char.IsHighSurrogate(line[cut - 1]))
        {
            cut--;
        }

        return string.Concat(line.AsSpan(0, cut), "...");
    }
}
