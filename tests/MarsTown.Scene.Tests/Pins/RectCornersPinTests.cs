using MarsTown.Scene.Menu;

namespace MarsTown.Scene.Tests.Pins;

/// <summary>
/// Pins the corners of a drawn rectangle, clockwise from the top left, in its two copies before they are merged: the
/// rectangle helper every box is drawn with (here the menu button) and the box of a name label (here a tooltip's).
/// </summary>
public class RectCornersPinTests
{
    private static Point2[] Corners(IEnumerable<Primitive> primitives, string part) =>
        [.. primitives.OfType<PolygonPrimitive>().First(p => p.Part == part).Points];

    [Fact]
    public void The_menu_button_is_a_rectangle_clockwise_from_its_top_left_corner()
    {
        Assert.Equal(
            [new(0, 652), new(68, 652), new(68, 720), new(0, 720)],
            Corners(MenuButtonDrawing.Draw(MenuState.Closed(""), SceneSize.Default), "menu_button"));
    }

    [Fact]
    public void A_label_box_is_a_rectangle_clockwise_from_its_top_left_corner_around_its_text()
    {
        var tooltip = Tooltip.Primitives("Hello", new Point2(100, 100), 1280);

        Assert.Equal([new(112, 112), new(149, 112), new(149, 125), new(112, 125)], Corners(tooltip, "label_box"));
        Assert.Equal(new Point2(116, 115), tooltip.OfType<TextPrimitive>().Single().Position);
    }
}
