namespace MarsTown.Game;

/// <summary>Renders a scene off screen to PNG bytes.</summary>
public static class SceneImage
{
    public static byte[] Png(Scene.Scene scene) => Png(scene, Scene.Camera.Default);

    /// <summary>The scene seen through <paramref name="camera"/>, as the window draws it.</summary>
    public static byte[] Png(Scene.Scene scene, Scene.Camera camera)
    {
        ArgumentNullException.ThrowIfNull(scene);
        return PngWriter.Encode(OffscreenRenderer.Render(scene.Width, scene.Height, device => PrimitiveRenderer.Draw(device, scene, camera)));
    }
}
