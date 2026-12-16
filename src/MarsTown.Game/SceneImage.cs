namespace MarsTown.Game;

/// <summary>Renders a scene off screen to PNG bytes.</summary>
public static class SceneImage
{
    public static byte[] Png(Scene.Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        return PngWriter.Encode(OffscreenRenderer.Render(scene.Width, scene.Height, device => PrimitiveRenderer.Draw(device, scene)));
    }
}
