namespace MarsTown.Scene.Menu;

/// <summary>The numbers of the menu button and dialog (016 research R9, docs/style-guide/menu.md); the controller hit-tests with the same rectangles.</summary>
public static class MenuLayout
{
    public const string Kind = "menu";
    public const int ButtonSide = SceneBuilder.TickerStripHeight;
    public const int DialogWidth = 480;
    public const int DialogHeight = 376;
    public const int TitleHeight = 40;
    public const int RowHeight = 28;
    public const int VisibleRows = 10;
    public const int FooterHeight = 56;
    public const int Inset = 16;
    public const int ButtonWidth = 100;
    public const int ButtonHeight = 26;
    public const int ButtonGap = 12;

    /// <summary>The menu button: a square at the left end of the ticker strip.</summary>
    public static Bounds Button(SceneSize size) => new(0, size.Height - ButtonSide, ButtonSide, size.Height);

    /// <summary>The dialog box, centered in the window.</summary>
    public static Bounds Dialog(SceneSize size)
    {
        var left = (size.Width - DialogWidth) / 2;
        var top = (size.Height - DialogHeight) / 2;
        return new Bounds(left, top, left + DialogWidth, top + DialogHeight);
    }

    /// <summary>The list area: ten rows under the title bar.</summary>
    public static Bounds List(SceneSize size)
    {
        var d = Dialog(size);
        return new Bounds(d.Left + Inset, d.Top + TitleHeight, d.Right - Inset, d.Top + TitleHeight + (VisibleRows * RowHeight));
    }

    /// <summary>The rectangle of the visible row <paramref name="visibleIndex"/> (0 to 9).</summary>
    public static Bounds Row(SceneSize size, int visibleIndex)
    {
        var list = List(size);
        var top = list.Top + (visibleIndex * RowHeight);
        return new Bounds(list.Left, top, list.Right, top + RowHeight);
    }

    public static Bounds Cancel(SceneSize size)
    {
        var d = Dialog(size);
        var top = d.Bottom - FooterHeight + ((FooterHeight - ButtonHeight) / 2);
        return new Bounds(d.Right - Inset - ButtonWidth, top, d.Right - Inset, top + ButtonHeight);
    }

    public static Bounds Ok(SceneSize size)
    {
        var cancel = Cancel(size);
        return cancel with { Left = cancel.Left - ButtonGap - ButtonWidth, Right = cancel.Left - ButtonGap };
    }
}
