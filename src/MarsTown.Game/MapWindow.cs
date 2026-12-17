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
    private readonly Desk.BeaconController? beacons;
    private KeyboardState lastKeys;
    private ButtonState lastButton;
    private Point2 pressedAt;
    private ButtonState lastMiddle;
    private readonly WheelSteps wheelSteps = new();
    private bool wasActive;

    public MapWindow(MapSession session, Desk.BeaconController? beacons = null)
    {
        this.session = session;
        this.beacons = beacons;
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

        UpdateBeacons(keys, gameTime.TotalGameTime);
        lastKeys = keys;
        UpdateMouse();

        base.Update(gameTime);
    }

    /// <summary>The middle button drags the map, the wheel zooms about the mouse; losing focus ends a drag (US7, US8).</summary>
    private void UpdateMouse()
    {
        var mouse = Mouse.GetState();
        var at = new Point2(mouse.X, mouse.Y);
        session.DeskOpen = beacons is { IsOpen: true };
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

    /// <summary>
    /// B, Shift+B, Enter and Escape go to the beacons; a left press and release at most 4 pixels apart is a click on the
    /// map or the open list panel (006 US6, FR-017, FR-020).
    /// </summary>
    private void UpdateBeacons(KeyboardState keys, TimeSpan now)
    {
        if (beacons is null)
        {
            return;
        }

        var shift = keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift);
        foreach (var key in new[] { Keys.B, Keys.Enter, Keys.Escape })
        {
            if (keys.IsKeyDown(key) && !lastKeys.IsKeyDown(key) && Desk.BeaconController.KeyFor(key, shift) is { } beaconKey)
            {
                beacons.Key(beaconKey, session.Scene);
            }
        }

        var mouse = Mouse.GetState();
        var at = new Point2(mouse.X, mouse.Y);
        if (mouse.LeftButton == ButtonState.Pressed && lastButton == ButtonState.Released)
        {
            pressedAt = at;
        }
        else if (mouse.LeftButton == ButtonState.Released && lastButton == ButtonState.Pressed && IsActive && Beacons.IsClick(pressedAt, at))
        {
            beacons.Click(session.Scene, session.Camera, at, session.Size);
        }

        lastButton = mouse.LeftButton;
        beacons.Update(now);
    }

    protected override void Draw(GameTime gameTime)
    {
        var mouse = Mouse.GetState();
        var point = new Point2(mouse.X, mouse.Y);
        var scene = IsActive ? session.SceneAt(point) : session.Scene;
        GraphicsDevice.Clear(Color.Black);
        PrimitiveRenderer.Draw(GraphicsDevice, beacons?.Map(scene) ?? scene, session.Camera);
        if (beacons is { IsOpen: true })
        {
            PrimitiveRenderer.Draw(GraphicsDevice, beacons.Panel(session.Size), Camera.Default);
        }

        base.Draw(gameTime);
    }
}
