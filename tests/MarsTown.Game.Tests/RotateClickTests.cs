using MarsTown.Scene;
using MarsTown.Scene.Menu;

namespace MarsTown.Game.Tests;

/// <summary>004 FR-032: clicks and hover on the rotate buttons in the session, and the --rotate render option.</summary>
public class RotateClickTests
{
    private static readonly Point2 RightButton = new(1250, 600);

    private readonly MapSession session = new(() => new ColonySnapshot("{}", "[]")) { ShowRotateButtons = true };

    public RotateClickTests() => session.Update(TimeSpan.Zero, focused: true);

    [Fact]
    public void One_click_on_a_button_is_one_step()
    {
        Assert.True(session.ClickRotate(RightButton));
        Assert.Equal(1, session.Heading);
        Assert.True(session.ClickRotate(new Point2(1180, 600)));
        Assert.Equal(0, session.Heading);
        Assert.False(session.ClickRotate(new Point2(600, 300)));
    }

    [Fact]
    public void Clicking_off_a_rotate_button_does_not_rebuild_the_scene()
    {
        var before = session.Scene;

        Assert.False(session.ClickRotate(new Point2(600, 300)));
        Assert.Same(before, session.Scene);
    }

    [Fact]
    public void Us13_sc6_a_press_and_release_between_two_updates_turns_one_step()
    {
        var queue = new InputQueue();
        var input = new PointerInput(queue);
        queue.Add(new PointerEvent(PointerKind.Down, MouseButton.Left, RightButton));
        queue.Add(new PointerEvent(PointerKind.Up, MouseButton.Left, RightButton));

        input.Apply(session, at => session.ClickRotate(at), active: true);

        Assert.Equal(1, session.Heading);
    }

    [Fact]
    public void Under_the_desk_the_buttons_do_nothing()
    {
        session.DeskOpen = true;

        Assert.False(session.ClickRotate(RightButton));
        Assert.Equal(0, session.Heading);
    }

    [Fact]
    public void Under_the_menu_dialog_the_buttons_do_nothing_and_show_no_tooltip()
    {
        session.Menu = new MenuState(MenuMode.List, [new MenuRow("Beta", MenuRowState.Ready, false, false)], 0, 0, null, @"C:\GitProjects", null, [], true, false);

        Assert.False(session.ClickRotate(RightButton));
        session.Rotate(1);

        Assert.Equal(0, session.Heading);
        Assert.DoesNotContain(session.SceneAt(RightButton).Primitives.OfType<TextPrimitive>(), t => t.Text == "Rotate right");
    }

    [Fact]
    public void Over_a_button_it_shows_its_tooltip_and_the_map_under_it_is_no_target()
    {
        var scene = session.SceneAt(RightButton);

        Assert.Contains(scene.Primitives.OfType<TextPrimitive>(), t => t.Text == "Rotate right");
        Assert.Null(session.HoverAt(RightButton));
    }

    [Fact]
    public void Render_takes_a_view_from_0_to_7_and_rejects_any_other()
    {
        var folder = Directory.CreateTempSubdirectory("marstown-rotate").FullName;
        try
        {
            var colony = Path.Combine(folder, "colony.json");
            File.WriteAllText(colony, """{"features":[{"id":"a","tasks_done":2,"tasks_remaining":2}]}""");
            byte[] Render(params string[] rotate)
            {
                var output = Path.Combine(folder, "out.png");
                Assert.Equal(0, Program.Run(["--render", colony, .. rotate, output], TextWriter.Null));
                return File.ReadAllBytes(output);
            }

            Assert.Equal(Render(), Render("--rotate", "0"));
            Assert.NotEqual(Render(), Render("--rotate", "2"));
            using var error = new StringWriter();
            Assert.Equal(2, Program.Run(["--render", colony, "--rotate", "8", Path.Combine(folder, "bad.png")], error));
            Assert.Contains("--rotate", error.ToString(), StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
