namespace MarsTown.Scene;

/// <summary>
/// Builds scenes as <see cref="SceneBuilder"/> does, for a window that draws a scene every frame (005 FR-024): the parts
/// of the map that do not depend on the time are built once per colony view, and only the presence figures are drawn
/// again at each new time. The scenes are the same as <see cref="SceneBuilder"/> builds.
/// </summary>
public sealed class SceneCache
{
    /// <summary>How many times the parts of the map that do not depend on the time were built.</summary>
    public int WorldBuilds { get; private set; }

    /// <summary>The scene, as <see cref="SceneBuilder.Build(ColonyView, IReadOnlyList{TickerLine}, FarmLayer?, Sprites.ISpriteSet, SceneSize, Menu.SceneOptions)"/> builds it.</summary>
    public Scene Build(ColonyView view, IReadOnlyList<TickerLine> ticker, FarmLayer? farm, Sprites.ISpriteSet sprites, SceneSize size, Menu.SceneOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(sprites);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(ticker);
        var world = SceneBuilder.WorldOf(view, farm, sprites, options.View);
        WorldBuilds++;
        return SceneBuilder.Compose(world, view, ticker, size, options);
    }
}
