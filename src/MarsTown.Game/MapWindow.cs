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
    private readonly Desk.DeskController? desk;
    private KeyboardState lastKeys;
    private ButtonState lastButton;
    private int lastWheel;
    private bool wasActive;

    public MapWindow(MapSession session, Desk.DeskController? desk = null)
    {
        this.session = session;
        this.desk = desk;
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

        UpdateDesk(keys, gameTime.TotalGameTime);
        lastKeys = keys;
        var wheel = Mouse.GetState().ScrollWheelValue;
        if (wheel != lastWheel)
        {
            session.Wheel((wheel - lastWheel) / 120);
            lastWheel = wheel;
        }

        base.Update(gameTime);
    }

    /// <summary>D opens or closes the colony center desk, Escape closes it, a left click goes to it (T028).</summary>
    private void UpdateDesk(KeyboardState keys, TimeSpan now)
    {
        if (desk is null)
        {
            return;
        }

        if (keys.IsKeyDown(Keys.D) && !lastKeys.IsKeyDown(Keys.D))
        {
            desk.Toggle();
        }

        if (keys.IsKeyDown(Keys.Escape) && !lastKeys.IsKeyDown(Keys.Escape))
        {
            desk.Close();
        }

        var mouse = Mouse.GetState();
        if (mouse.LeftButton == ButtonState.Pressed && lastButton == ButtonState.Released)
        {
            desk.Click(new Point2(mouse.X, mouse.Y));
        }

        lastButton = mouse.LeftButton;
        desk.Update(now);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (desk is { IsOpen: true })
        {
            GraphicsDevice.Clear(Color.Black);
            PrimitiveRenderer.Draw(GraphicsDevice, desk.Scene, Camera.Default);
            base.Draw(gameTime);
            return;
        }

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
