using MarsTown.Scene.Tests.Pins;

namespace MarsTown.Scene.Tests.Presence;

/// <summary>017 T014, FR-006, SC-004: one bright red for anonymous agents, used by nothing else.</summary>
public sealed class AnonymousPaletteTests
{
    [Fact]
    public void The_anonymous_red_is_FF2A2A()
    {
        Assert.Equal(new Rgba(0xff, 0x2a, 0x2a), Palette.Anonymous);
    }

    [Fact]
    public void It_differs_from_the_wounded_alien_red_and_from_every_named_agent_color()
    {
        Assert.NotEqual(new Rgba(0xe8, 0x4a, 0x4a), Palette.Anonymous);
        foreach (var name in new[] { "Hodor", "Floyd", "Wright", "Scrooge", "Carol", "Xavier", "Picard", "Belle", "Newton", "Ada", "Zed" })
        {
            for (var index = 0; index < 8; index++)
            {
                Assert.NotEqual(Palette.Anonymous, Palette.Agent(name, index));
            }
        }
    }

    [Fact]
    public void No_sample_scene_uses_it_except_on_anonymous_figures()
    {
        foreach (var (name, scene) in SceneOutputPinTests.Scenes())
        {
            var uses = scene.Primitives.Concat(scene.Labels)
                .Where(p => UsesAnonymousRed(p) && !p.ObjectId.StartsWith("anon:", StringComparison.Ordinal))
                .Select(p => $"{p.ObjectId}/{p.Part}")
                .ToList();
            Assert.True(uses.Count == 0, $"{name}: {string.Join(", ", uses.Take(5))}");
        }
    }

    [Fact]
    public void The_anonymous_sample_scene_has_red_bodies_and_no_named_scene_has_any()
    {
        var scenes = SceneOutputPinTests.Scenes().ToList();
        Assert.Contains(scenes, s => s.Name == "anonymous" && s.Scene.Primitives.Any(UsesAnonymousRed));
        Assert.DoesNotContain(scenes, s => !s.Name.StartsWith("anonymous", StringComparison.Ordinal) && s.Scene.Primitives.Any(UsesAnonymousRed));
    }

    internal static bool UsesAnonymousRed(Primitive p) => p switch
    {
        PolygonPrimitive polygon => SameRgb(polygon.Color) || SameRgb(polygon.OutlineColor),
        LinePrimitive line => SameRgb(line.Color),
        TextPrimitive text => SameRgb(text.Color),
        _ => false,
    };

    private static bool SameRgb(Rgba c) => c.R == Palette.Anonymous.R && c.G == Palette.Anonymous.G && c.B == Palette.Anonymous.B;
}
