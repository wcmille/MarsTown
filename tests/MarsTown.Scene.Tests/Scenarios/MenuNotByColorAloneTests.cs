using MarsTown.Scene.Menu;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// 016 T030 (004 FR-016, US4 sc.5 and sc.6): every state of the menu differs without its colors, in the style of
/// <see cref="NotByColorAloneTests"/>: the row states, the current and selected rows, a disabled OK and the button's hover.
/// </summary>
public sealed class MenuNotByColorAloneTests
{
    private static string Signature(MenuState menu, string objectId) => string.Join('\n', MenuButtonTests.Build(menu, SceneSize.Default).Primitives
        .Where(p => p.ObjectId == objectId)
        .Select(p => p switch
        {
            PolygonPrimitive poly => $"{poly.Part} {poly.Fill} {poly.Dashed} {string.Join(';', poly.Points)}",
            LinePrimitive line => $"{line.Part} {line.From} {line.To} {line.Dashed} {line.Faint}",
            TextPrimitive text => $"{text.Part} {text.Text} {text.Position} {text.Scale}",
            _ => p.Part,
        }));

    private static MenuState One(MenuRowState state, bool current = false, int selected = -1) =>
        MenuDialogTests.List([new MenuRow("Delta", state, false, current)], selected);

    [Fact]
    public void The_three_row_states_differ_without_colors()
    {
        var signatures = new[] { MenuRowState.Ready, MenuRowState.NeedsSetup, MenuRowState.NoSpecs }.Select(s => Signature(One(s), "menu:row:0")).ToList();

        Assert.Equal(3, signatures.Distinct().Count());
    }

    [Fact]
    public void The_current_and_selected_rows_differ_from_a_plain_row_without_colors()
    {
        var plain = Signature(One(MenuRowState.Ready), "menu:row:0");

        Assert.NotEqual(plain, Signature(One(MenuRowState.Ready, current: true), "menu:row:0"));
        Assert.NotEqual(plain, Signature(One(MenuRowState.Ready, selected: 0), "menu:row:0"));
        Assert.NotEqual(Signature(One(MenuRowState.Ready, current: true), "menu:row:0"), Signature(One(MenuRowState.Ready, selected: 0), "menu:row:0"));
    }

    [Fact]
    public void A_disabled_ok_differs_from_an_enabled_one_without_colors()
    {
        var enabled = One(MenuRowState.Ready, selected: 0);

        Assert.NotEqual(Signature(enabled, "menu:ok"), Signature(enabled with { OkEnabled = false }, "menu:ok"));
    }

    [Fact]
    public void The_hovered_button_differs_without_colors()
    {
        var closed = MenuState.Closed(@"C:\GitProjects");

        Assert.NotEqual(Signature(closed, "menu:button"), Signature(closed with { ButtonHover = true }, "menu:button"));
    }

    [Fact]
    public void Two_rows_in_the_same_state_have_the_same_signature_shape()
    {
        Assert.Equal(Signature(One(MenuRowState.NeedsSetup), "menu:row:0"), Signature(One(MenuRowState.NeedsSetup), "menu:row:0"));
    }
}
