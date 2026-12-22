using MarsTown.Scene;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MarsTown.Game;

/// <summary>
/// Draws sprite primitives (012 US5): decodes each PNG once for the life of the drawer and stretches it over the sprite's box. A file that
/// cannot be decoded is skipped without an error, so the scene stays valid. The device states of the shape batch are
/// restored after each sprite.
/// </summary>
internal sealed class SpriteDrawer(GraphicsDevice device) : IDisposable
{
    private readonly Dictionary<string, Texture2D?> textures = new(StringComparer.Ordinal);
    private SpriteBatch? batch;

    public void Draw(SpritePrimitive sprite, Camera view)
    {
        if (Texture(sprite.Path) is not { } texture)
        {
            return;
        }

        var from = view.ToScreen(sprite.TopLeft);
        var to = view.ToScreen(new Point2(sprite.TopLeft.X + sprite.Width, sprite.TopLeft.Y + sprite.Height));
        batch ??= new SpriteBatch(device);
        batch.Begin(SpriteSortMode.Immediate, BlendState.NonPremultiplied, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
        batch.Draw(texture, new Rectangle(from.X, from.Y, to.X - from.X, to.Y - from.Y), Color.White);
        batch.End();
        device.RasterizerState = RasterizerState.CullNone;
        device.BlendState = BlendState.NonPremultiplied;
        device.DepthStencilState = DepthStencilState.None;
    }

    public void Dispose()
    {
        foreach (var texture in textures.Values)
        {
            texture?.Dispose();
        }

        batch?.Dispose();
    }

    private Texture2D? Texture(string path)
    {
        if (!textures.TryGetValue(path, out var texture))
        {
            texture = Decode(path);
            textures[path] = texture;
        }

        return texture;
    }

    private Texture2D? Decode(string path)
    {
        try
        {
            using var stream = new MemoryStream(File.ReadAllBytes(path));
            return Texture2D.FromStream(device, stream);
        }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }
}
