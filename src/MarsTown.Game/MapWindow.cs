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
    private ButtonState lastMiddle;
    private readonly WheelSteps wheelSteps = new();
    private bool wasActive;

    public MapWindow(MapSession session, Desk.DeskController? desk = null)
    {
        this.session = session;
        this.desk = desk;
        graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = SceneBuilder.Width,
            PreferredBackBufferHeight = SceneBuilder.Height,
            HardwareModeSwitch = false,
        };
        IsMouseVisible = true;
        Window.Title = "MarsTown";
        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += (_, _) => Apply(session.Resize(Window.ClientBounds.Width, Window.ClientBounds.Height));
    }

    private readonly GraphicsDeviceManager graphics;

    /// <summary>Sets the back buffer to the session's size (US11): the map fills the window at the same scale.</summary>
    private void Apply(SceneSize size, bool force = false)
    {
        if (!force && graphics.PreferredBackBufferWidth == size.Width && graphics.PreferredBackBufferHeight == size.Height)
        {
            return;
        }

        graphics.PreferredBackBufferWidth = size.Width;
        graphics.PreferredBackBufferHeight = size.Height;
        graphics.ApplyChanges();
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

        if (keys.IsKeyDown(Keys.F11) && !lastKeys.IsKeyDown(Keys.F11))
        {
            var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            var size = session.ToggleFullScreen(new SceneSize(display.Width, display.Height));
            graphics.IsFullScreen = session.FullScreen;
            Apply(size, force: true);
        }

        UpdateDesk(keys, gameTime.TotalGameTime);
        lastKeys = keys;
        UpdateMouse();

        base.Update(gameTime);
    }

    /// <summary>The middle button drags the map, the wheel zooms about the mouse; losing focus ends a drag (US7, US8).</summary>
    private void UpdateMouse()
    {
        var mouse = Mouse.GetState();
        var at = new Point2(mouse.X, mouse.Y);
        session.DeskOpen = desk is { IsOpen: true };
        if (!IsActive)
        {
            session.FocusLost();
        }
        else if (mouse.MiddleButton == ButtonState.Pressed && lastMiddle == ButtonState.Released)
        {
            session.BeginDrag(MouseButton.Middle, at);
        }
        else if (mouse.MiddleButton == ButtonState.Released)
        {
            session.EndDrag();
        }
        else
        {
            session.DragTo(at);
        }

        lastMiddle = mouse.MiddleButton;
        if (wheelSteps.Take(mouse.ScrollWheelValue) is not 0 and var steps)
        {
            session.Wheel(steps, at);
        }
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
            var origin = DeskOrigin();
            desk.Click(new Point2(mouse.X - origin.X, mouse.Y - origin.Y));
        }

        lastButton = mouse.LeftButton;
        desk.Update(now);
    }

    /// <summary>The desk keeps its own 1280 by 720 layout, centered in a bigger window (D11).</summary>
    private Point2 DeskOrigin() =>
        new(Math.Max(0, (session.Size.Width - SceneBuilder.Width) / 2), Math.Max(0, (session.Size.Height - SceneBuilder.Height) / 2));

    protected override void Draw(GameTime gameTime)
    {
        if (desk is { IsOpen: true })
        {
            GraphicsDevice.Clear(Color.Black);
            var full = GraphicsDevice.Viewport;
            var origin = DeskOrigin();
            GraphicsDevice.Viewport = new Viewport(origin.X, origin.Y, Math.Min(desk.Scene.Width, full.Width), Math.Min(desk.Scene.Height, full.Height));
            PrimitiveRenderer.Draw(GraphicsDevice, desk.Scene, Camera.Default);
            GraphicsDevice.Viewport = full;
            base.Draw(gameTime);
            return;
        }

        var mouse = Mouse.GetState();
        var point = new Point2(mouse.X, mouse.Y);
        var scene = IsActive ? session.SceneAt(point) : session.Scene;
        GraphicsDevice.Clear(Color.Black);
        PrimitiveRenderer.Draw(GraphicsDevice, scene, session.Camera);
        base.Draw(gameTime);
    }
}
