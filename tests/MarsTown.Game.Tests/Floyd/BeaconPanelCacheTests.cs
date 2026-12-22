using System.Text.Json.Nodes;
using MarsTown.Game.Desk;
using MarsTown.Scene;

namespace MarsTown.Game.Tests.Floyd;

/// <summary>The window asks for the panel every frame; it is built again only when the desk, the panel state or the size changes.</summary>
public sealed class BeaconPanelCacheTests
{
    [Fact]
    public void The_panel_is_built_again_only_when_its_inputs_change()
    {
        var controller = new BeaconController(() => new JsonObject(), actions: null);
        var first = controller.Panel(SceneSize.Default);

        Assert.Same(first, controller.Panel(SceneSize.Default));
        var resized = controller.Panel(new SceneSize(800, 600));
        Assert.NotSame(first, resized);
        Assert.Equal(BeaconPanel.Build(new JsonObject(), new BeaconPanelState(), new SceneSize(800, 600), MarsTown.Game.Tests.Desk.BeaconPanelTests.Kinds), resized);
    }
}
