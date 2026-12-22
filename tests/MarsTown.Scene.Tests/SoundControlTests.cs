using MarsTown.Scene.Menu;
using MarsTown.Scene.Sprites;

namespace MarsTown.Scene.Tests;

/// <summary>015 FR-009, D5, US3 sc.4 and the mockup docs/mockups/2026-12-21/Sound.html: the sound control.</summary>
public sealed class SoundControlTests
{
    public static TheoryData<int, int> Sizes() => new() { { 1280, 720 }, { 640, 480 }, { 1920, 1080 }, { 1080, 1920 } };

    private static IReadOnlyList<Primitive> Draw(bool muted, int percent, bool hover = false) =>
        SoundControl.Draw(new SoundControlState(muted, percent), SceneSize.Default, hover);

    private static IEnumerable<string> Texts(IEnumerable<Primitive> items) => items.OfType<TextPrimitive>().Select(t => t.Text);

    private static int Count(IEnumerable<Primitive> items, string part) => items.Count(p => p.Part == part);

    [Theory]
    [MemberData(nameof(Sizes))]
    public void The_box_is_the_right_end_of_the_ticker_strip(int width, int height)
    {
        var box = SoundControl.Box(new SceneSize(width, height));
        Assert.Equal(new Bounds(width - SoundControl.Width, height - SceneBuilder.TickerStripHeight, width, height), box);
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Everything_but_the_tooltip_is_inside_the_box_and_the_tooltip_inside_the_window(int width, int height)
    {
        var size = new SceneSize(width, height);
        var box = SoundControl.Box(size);
        var items = SoundControl.Draw(new SoundControlState(false, 100), size, hover: true);
        Assert.All(items.Where(p => p.Kind != "tooltip").OfType<PolygonPrimitive>().SelectMany(p => p.Points), p => Assert.True(p.X >= box.Left && p.X <= box.Right && p.Y >= box.Top && p.Y <= box.Bottom, p.ToString()));
        Assert.All(items.Where(p => p.Kind != "tooltip").OfType<TextPrimitive>(), t => Assert.True(t.Position.X + BitmapFont.Measure(t.Text, t.Scale).Width <= box.Right, t.Text));
        Assert.All(items.Where(p => p.Kind == "tooltip").OfType<PolygonPrimitive>().SelectMany(p => p.Points), p => Assert.True(p.X >= 0 && p.X <= width && p.Y >= 0 && p.Y < box.Top, p.ToString()));
    }

    [Fact]
    public void Muted_shows_a_cross_and_the_words_sound_off()
    {
        var items = Draw(muted: true, 50);
        Assert.Contains(SoundControl.OffText, Texts(items));
        Assert.Contains("Volume 50%", Texts(items));
        Assert.Equal(2, Count(items, "sound_cross"));
        Assert.DoesNotContain(items, p => p.Part.StartsWith("sound_arc", StringComparison.Ordinal));
        Assert.Equal(1, Count(items, "sound_speaker"));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, 1)]
    [InlineData(30, 1)]
    [InlineData(40, 2)]
    [InlineData(70, 2)]
    [InlineData(80, 3)]
    [InlineData(100, 3)]
    public void On_shows_arcs_by_volume_and_the_words_sound_on(int percent, int arcs)
    {
        var items = Draw(muted: false, percent);
        Assert.Equal(arcs, SoundControl.Arcs(percent));
        Assert.Contains(SoundControl.OnText, Texts(items));
        Assert.Contains($"Volume {percent}%", Texts(items));
        Assert.Equal(0, Count(items, "sound_cross"));
        Assert.Equal(arcs, items.Select(p => p.Part).Where(p => p.StartsWith("sound_arc", StringComparison.Ordinal)).Distinct().Count());
    }

    [Fact]
    public void On_and_off_differ_by_shape_and_word_not_by_color_alone()
    {
        static IEnumerable<string> Shape(IEnumerable<Primitive> items) => items.Select(p => p.Part).Distinct().Order();
        var on = Draw(false, 50);
        var off = Draw(true, 50);
        Assert.NotEqual(Shape(on), Shape(off));
        Assert.NotEqual(Texts(on), Texts(off));
    }

    [Fact]
    public void Hover_adds_a_second_border_and_the_tooltip()
    {
        var plain = Draw(false, 50);
        var hovered = Draw(false, 50, hover: true);
        Assert.Equal(0, Count(plain, "sound_hover"));
        Assert.Equal(1, Count(hovered, "sound_hover"));
        Assert.DoesNotContain(SoundControl.Hint, Texts(plain));
        Assert.Contains(SoundControl.Hint, Texts(hovered));
    }

    [Fact]
    public void Its_parts_are_screen_parts_of_the_ticker()
    {
        Assert.All(Draw(false, 50).Where(p => p.Kind != "tooltip"), p => Assert.Equal(("sound", "ticker"), (p.ObjectId, p.Kind)));
    }

    [Fact]
    public void The_scene_draws_it_only_when_asked()
    {
        var view = ColonyView.Empty with { Features = [new FeatureView("001", 1, "One", "In progress", true, "solid", 1, 2, false, 0.5)] };
        TickerLine[] lines = [new("Hodor", "2026-12-21T10:00:00Z", "started work", false)];
        var without = SceneBuilder.Build(view, lines, null, EmptySpriteSet.Instance, SceneSize.Default, SceneOptions.None);
        var with = SceneBuilder.Build(view, lines, null, EmptySpriteSet.Instance, SceneSize.Default, new SceneOptions { Sound = new SoundControlState(true, 50) });
        Assert.DoesNotContain(without.Primitives, p => p.ObjectId == SoundControl.ObjectId);
        Assert.Contains(with.Primitives, p => p.ObjectId == SoundControl.ObjectId);
        Assert.Equal(without.Primitives, with.Primitives.Where(p => p.ObjectId != SoundControl.ObjectId));
    }

    [Fact]
    public void A_long_ticker_line_is_cut_before_the_box()
    {
        var view = ColonyView.Empty with { Features = [new FeatureView("001", 1, "One", "In progress", true, "solid", 1, 2, false, 0.5)] };
        TickerLine[] lines = [new("Hodor", "2026-12-21T10:00:00Z", new string('x', 400), false)];
        var size = new SceneSize(640, 480);
        var scene = SceneBuilder.Build(view, lines, null, EmptySpriteSet.Instance, size, new SceneOptions { Sound = new SoundControlState(false, 50), ProjectMenu = MenuState.Closed("C:\\") });
        var text = scene.Primitives.OfType<TextPrimitive>().Single(t => t.Part == "ticker_text");
        Assert.True(text.Position.X + BitmapFont.Measure(text.Text, 1).Width <= SoundControl.Box(size).Left, text.Text.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
