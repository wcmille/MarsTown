using MarsTown.Colony.Model;
using MarsTown.Colony.Sources;

namespace MarsTown.Desk.Beacons;

/// <summary>
/// Draft specs awaiting Planned, from the colony's features (the spec file is the authority). Raised by the agent of
/// the spec's latest <c>spec_status</c> event, else "spec file" with no time (research R6, P3). A spec shown as Draft
/// because its status line is missing or not recognized carries the model's warning as its note.
/// </summary>
public sealed class DraftSpecBeacon : IBeaconKind
{
    public const string SpecFile = "spec file";

    private static readonly string[] DraftWarnings = [SpecReader.StatusMissing, SpecReader.StatusUnrecognized, "spec-file-missing"];

    public string Name => "draft-spec";

    public string Label => "Draft specs awaiting Planned";

    public IReadOnlyList<BeaconAction> Actions { get; } =
        [new("mark-planned", "Mark Planned", (desk, actor, feature, confirmed) => desk.MarkPlanned(actor, feature, confirmed))];

    public IReadOnlyList<BeaconItem> List(DeskContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var latest = context.StoreState == StoreState.Available
            ? context.Store!.SpecStatus(null).Rows.ToDictionary(r => (string)r["feature"]!, StringComparer.Ordinal)
            : [];
        return
        [
            .. context.Colony.Features
                .Where(f => f.Status == FeatureStatus.Draft)
                .Select(f =>
                {
                    var status = latest.GetValueOrDefault(f.Id);
                    var note = context.Colony.Warnings.FirstOrDefault(w => w.Subject == f.Id && DraftWarnings.Contains(w.Code))?.Message;
                    return new BeaconItem(f.Id, f.Id, (string?)status?["agent"] ?? SpecFile, (string?)status?["recorded_at"], false, f.Name, note);
                }),
        ];
    }
}
