using MarsTown.Scene;

namespace MarsTown.Game.Desk;

/// <summary>
/// What a click on the list panel can hit, the one owner of each target's object id and hit part: the panel draws a
/// target's polygon under <see cref="Id"/> and <see cref="Part"/>, and the controller reads the hit polygon back with
/// <see cref="Of"/> to act on it.
/// </summary>
/// <param name="Id">The object id of the target's primitives.</param>
/// <param name="Part">The part of the polygon a click hits.</param>
public abstract record PanelTarget(string Id, string Part)
{
    private const string StripPrefix = "strip:";
    private const string ItemPrefix = "item:";
    private const string ButtonPrefix = "action";
    private const string ClosePart = "close_box";
    private const string StripPart = "strip_beacon";
    private const string ItemPart = "item_box";
    private const string ButtonPart = "item_button_box";
    private const string DialogPart = "dialog_button_box";

    /// <summary>The target a hit polygon stands for; null when the polygon is no target.</summary>
    public static PanelTarget? Of(PolygonPrimitive polygon)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        var id = polygon.ObjectId;
        return polygon.Part switch
        {
            ClosePart => new Close(),
            StripPart => new Strip(id[StripPrefix.Length..]),
            ItemPart => new Item(id[ItemPrefix.Length..]),
            ButtonPart => Button.Parse(id),
            DialogPart when id == new Confirm().Id => new Confirm(),
            DialogPart when id == new Cancel().Id => new Cancel(),
            _ => null,
        };
    }

    /// <summary>The close mark at the top right.</summary>
    public sealed record Close() : PanelTarget("panel:close", ClosePart);

    /// <summary>A kind's shape in the strip; a click opens that kind's list.</summary>
    public sealed record Strip(string Kind) : PanelTarget(StripPrefix + Kind, StripPart);

    /// <summary>An item of the open list; a click selects it or clears its selection.</summary>
    public sealed record Item(string? Ref) : PanelTarget(ItemPrefix + Ref, ItemPart);

    /// <summary>An action button of the selected item: the verb its kind declares and the item's ref.</summary>
    public sealed record Button(string Verb, string? Ref) : PanelTarget($"{ButtonPrefix}:{Verb}:{Ref}", ButtonPart)
    {
        internal static Button Parse(string id)
        {
            var parts = id.Split(':', 3);
            return new Button(parts[1], parts[2]);
        }
    }

    /// <summary>The confirmation's Confirm button.</summary>
    public sealed record Confirm() : PanelTarget("dialog:confirm", DialogPart);

    /// <summary>The confirmation's Cancel button.</summary>
    public sealed record Cancel() : PanelTarget("dialog:cancel", DialogPart);
}
