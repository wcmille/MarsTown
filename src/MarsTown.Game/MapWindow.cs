using MarsTown.Scene;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace MarsTown.Game;

/// <summary>
/// The game window: a thin shell over <see cref="MapSession"/>. It turns keys and the wheel into camera moves, asks the
/// session to refresh, and draws its scene and the hover tooltip. All decisions are in the tested session.
/// </summary>
public sealed class MapWindow : Microsoft.Xna.Framework.Game
{
    private readonly MapSession session;
    private KeyboardState lastKeys;
    private int lastWheel;
    private bool wasActive;

    public MapWindow(MapSession session)
    {
        this.session = session;
        _ = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = SceneBuilder.Width,
            PreferredBackBufferHeight = SceneBuilder.Height,
        };
        IsMouseVisible = true;
        Window.Title = "MarsTown";
    }

    protected override void Update(GameTime gameTime)
    {
        ArgumentNullException.ThrowIfNull(gameTime);
        session.Update(gameTime.TotalGameTime, focused: IsActive && !wasActive);
        wasActive = IsActive;

        var keys = Keyboard.GetState();
        foreach (var (key, direction) in new[] { (Keys.Left, Direction.Left), (Keys.Right, Direction.Right), (Keys.Up, Direction.Up), (Keys.Down, Direction.Down) })
        {
            if (keys.IsKeyDown(key) && !lastKeys.IsKeyDown(key))
            {
                session.Key(direction);
            }
        }

        lastKeys = keys;
        var wheel = Mouse.GetState().ScrollWheelValue;
        if (wheel != lastWheel)
        {
            session.Wheel((wheel - lastWheel) / 120);
            lastWheel = wheel;
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        var mouse = Mouse.GetState();
        var point = new Point2(mouse.X, mouse.Y);
        var scene = session.Scene;
        if (session.HoverAt(point) is string name)
        {
            scene = scene with { Primitives = [.. scene.Primitives, .. Tooltip.Primitives(name, point)] };
        }

        GraphicsDevice.Clear(Color.Black);
        PrimitiveRenderer.Draw(GraphicsDevice, scene, session.Camera);
        base.Draw(gameTime);
    }
}
