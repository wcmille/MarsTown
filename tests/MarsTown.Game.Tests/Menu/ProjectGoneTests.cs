using MarsTown.Scene;
using MarsTown.Scene.Menu;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Game.Tests.Menu;

/// <summary>016 T035 (US6 sc.5): the open project's folder disappears; the map keeps its last picture and says so once.</summary>
public sealed class ProjectGoneTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "marstown-gone-" + Guid.NewGuid().ToString("N"), "Alpha");

    public ProjectGoneTests()
    {
        Directory.CreateDirectory(Path.Combine(folder, "specs", "001-a"));
        File.WriteAllText(Path.Combine(folder, "specs", "001-a", "spec.md"), "# Feature Specification: A\n\n**Status**: Draft\n");
    }

    public void Dispose()
    {
        var parent = Path.GetDirectoryName(folder)!;
        if (Directory.Exists(parent))
        {
            Directory.Delete(parent, recursive: true);
        }
    }

    private static IEnumerable<string> TickerTexts(MapSession session) =>
        session.Scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "ticker_text").Select(t => t.Text);

    [Fact]
    public void A_deleted_project_keeps_its_last_picture_and_logs_gone_once()
    {
        var session = MapSession.ForFolder(folder, new TestClock());
        session.Update(TimeSpan.Zero, focused: false);
        var view = session.View;
        Assert.Single(view.Features);

        Directory.Delete(folder, recursive: true);
        session.Update(TimeSpan.FromSeconds(3), focused: false);
        session.Update(TimeSpan.FromSeconds(6), focused: false);
        session.Update(TimeSpan.FromSeconds(9), focused: true);

        Assert.Same(view, session.View);
        Assert.Contains(session.Scene.Primitives, p => p.ObjectId == "building:001-a");
        Assert.Single(TickerTexts(session), t => t == "Project Alpha is gone; open another from the menu.");
    }

    [Fact]
    public void The_menu_still_opens_over_a_gone_project()
    {
        var session = MapSession.ForFolder(folder, new TestClock());
        session.Update(TimeSpan.Zero, focused: false);
        Directory.Delete(folder, recursive: true);
        session.Update(TimeSpan.FromSeconds(3), focused: false);

        session.Menu = new MenuState(MenuMode.List, [new MenuRow("Beta", MenuRowState.Ready, false, false)], 0, 0, folder, @"C:\GitProjects", null, [], true, false);

        Assert.Contains(session.Scene.Primitives, p => p.Part == "menu_dialog");
        Assert.Contains(session.Scene.Primitives, p => p.ObjectId == "building:001-a");
    }
}
