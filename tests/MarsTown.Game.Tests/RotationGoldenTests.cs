using MarsTown.Colony.Model;
using MarsTown.Scene;
using MarsTown.Scene.Menu;
using MarsTown.Scene.Sprites;

namespace MarsTown.Game.Tests;

/// <summary>
/// Golden images of 004 US12 and US13 (T103): the 8 views of one colony with an occupied building, the rotate buttons and
/// a colony with 10 houses.
/// <see cref="Every_candidate_render_repeats"/> writes the renders next to the test binaries.
/// </summary>
public class RotationGoldenTests
{

    private static ColonyView Town(int houses) => ColonyView.Empty with
    {
        ModelVersion = 1,
        Features =
        [
            .. Enumerable.Range(0, 7).Select(i => new FeatureView($"f{i}", i, $"Feature {i}", "In progress", true, "solid", 2 + i, 10, false, (2 + i) / 10.0)),
        ],
        Agents =
        [
            new AgentView("Hodor", "house:hodor", "construction-site:f3"),
            .. Enumerable.Range(1, houses - 1).Select(i => new AgentView($"Agent{i}", $"house:a{i}", null)),
        ],
    };

    private static byte[] Render(int houses, int view, bool buttons = false) =>
        SceneImage.Png(SceneBuilder.Build(Town(houses), [], null, EmptySpriteSet.Instance, SceneSize.Default, new SceneOptions { View = view, RotateButtons = buttons }));

    internal static readonly Dictionary<string, Func<byte[]>> Images = new(
        [
            .. Enumerable.Range(0, 8).Select(v => KeyValuePair.Create<string, Func<byte[]>>($"rotation-view-{v}", () => Render(5, v))),
            KeyValuePair.Create<string, Func<byte[]>>("rotation-buttons", () => Render(5, 0, buttons: true)),
            KeyValuePair.Create<string, Func<byte[]>>("town-10-houses", () => Render(10, 0)),
        ]);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void Each_view_matches_the_approved_golden(int view) => Compare($"rotation-view-{view}");

    [Fact]
    public void The_rotate_buttons_match_the_approved_golden() => Compare("rotation-buttons");

    [Fact]
    public void A_colony_with_10_houses_matches_the_approved_golden() => Compare("town-10-houses");

    /// <summary>The buttons are screen parts: they are drawn where clicks are tested, however the map is moved (FR-032).</summary>
    [Fact]
    public void The_rotate_buttons_stay_put_when_the_camera_moves()
    {
        var scene = SceneBuilder.Build(Town(2), [], null, EmptySpriteSet.Instance, SceneSize.Default, new SceneOptions { RotateButtons = true });
        var box = RotateButtons.Left(SceneSize.Default);
        var right = RotateButtons.Right(SceneSize.Default);

        byte[] Buttons(Camera camera)
        {
            var image = OffscreenRenderer.Render(scene.Width, scene.Height, d => PrimitiveRenderer.Draw(d, scene, camera));
            return
            [
                .. Enumerable.Range(box.Top, box.Height).SelectMany(y =>
                    image.Rgba.Skip(4 * ((y * image.Width) + box.Left)).Take(4 * (right.Right - box.Left))),
            ];
        }

        Assert.Equal(Buttons(Camera.Default), Buttons(new Camera(-100, -60, 1.5)));
    }

    private static void Compare(string name) => GoldenTests.CompareWithGolden(name, Images[name]());

    [Fact]
    public void Every_candidate_render_repeats()
    {
        foreach (var (name, render) in Images)
        {
            var png = render();
            Assert.Equal(png, render());
            File.WriteAllBytes(Path.Combine(AppContext.BaseDirectory, name + ".actual.png"), png);
        }
    }
}
