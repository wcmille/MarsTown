namespace MarsTown.Workplaces;

/// <summary>
/// A <c>suggestion</c> or <c>finding</c> with no later <c>resolved</c> from the same agent naming its id (data-model.md
/// Open item). Derived from events; nothing is stored. All text is data.
/// </summary>
/// <param name="Agent">The agent that raised it, as reported.</param>
/// <param name="Kind"><c>suggestion</c> or <c>finding</c>.</param>
/// <param name="Id">The item's <c>detail.id</c>.</param>
/// <param name="Title">The first event's <c>detail.title</c>, whole.</param>
/// <param name="NeedsDecision">A finding's <c>detail.needs_decision</c>; false when absent.</param>
/// <param name="RaisedAt">When the first event was recorded, as the store writes it.</param>
/// <param name="EventId">The first event's id.</param>
/// <param name="Feature">The first event's <c>feature</c>, as reported; null when it names none.</param>
public sealed record OpenItem(string Agent, string Kind, string Id, string Title, bool NeedsDecision, string RaisedAt, long EventId, string? Feature = null);
