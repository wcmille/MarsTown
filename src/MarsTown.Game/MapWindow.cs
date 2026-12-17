using MarsTown.Game.Menu;
using MarsTown.Scene;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace MarsTown.Game;

/// <summary>
/// The game window: a thin shell over the open project's <see cref="MapSession"/> and the project menu (016). It turns
/// keys and the wheel into camera moves, asks the session to refresh, and draws its scene and the hover tooltip. While
/// the project dialog is open every input goes to the menu and none to the map or the desk (FR-004). All decisions are
/// in the tested session, controller and switcher.
/// </summary>
public sealed class MapWindow : Microsoft.Xna.Framework.Game
{
    private static readonly TimeSpan DoubleClickTime = TimeSpan.FromMilliseconds(400);

    private readonly ProjectMenu menu;
    private KeyboardState lastKeys;
    private ButtonState lastButton;
    private Point2 pressedAt;
    private ButtonState lastMiddle;
    private readonly WheelSteps wheelSteps = new();
    private bool wasActive;
    private (TimeSpan At, Point2 Where)? lastClick;

    public MapWindow(ProjectMenu menu)
    {
        ArgumentNullException.ThrowIfNull(menu);
        this.menu = menu;
        graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = SceneBuilder.Width,
            PreferredBackBufferHeight = SceneBuilder.Height,
            HardwareModeSwitch = false,
        };
        IsMouseVisible = true;
        Window.Title = "MarsTown";
        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += (_, _) => Apply(Session.Resize(Window.ClientBounds.Width, Window.ClientBounds.Height));
    }

    private readonly GraphicsDeviceManager graphics;

    private MapSession Session => menu.Host.Session.Map;

    private Desk.BeaconController? Beacons => menu.Host.Session.Beacons;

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
        Session.Update(gameTime.TotalGameTime, focused: IsActive && !wasActive);
        wasActive = IsActive;

        var keys = Keyboard.GetState();
        if (!UpdateMenuKeys(keys))
        {
            UpdateMapKeys(keys);
            UpdateBeacons(keys, gameTime.TotalGameTime);
        }

        lastKeys = keys;
        UpdateMouse(gameTime.TotalGameTime);
        menu.Show();

        base.Update(gameTime);
    }

    private bool Pressed(KeyboardState keys, Keys key) => keys.IsKeyDown(key) && !lastKeys.IsKeyDown(key);

    /// <summary>F2 opens the menu; while it is open every menu key goes to it. True when the menu took the keys.</summary>
    private bool UpdateMenuKeys(KeyboardState keys)
    {
        if (!menu.Controller.IsOpen)
        {
            if (Pressed(keys, Keys.F2))
            {
                menu.Do(menu.Controller.Key(MenuKey.F2));
            }

            return false;
        }

        foreach (var key in new[] { Keys.Up, Keys.Down, Keys.Home, Keys.End, Keys.PageUp, Keys.PageDown, Keys.Enter, Keys.Escape })
        {
            if (Pressed(keys, key) && ProjectMenu.KeyFor(key) is { } menuKey)
            {
                menu.Do(menu.Controller.Key(menuKey));
            }
        }

        return true;
    }

    private void UpdateMapKeys(KeyboardState keys)
    {
        foreach (var (key, direction) in new[] { (Keys.Left, Direction.Left), (Keys.Right, Direction.Right), (Keys.Up, Direction.Up), (Keys.Down, Direction.Down) })
        {
            if (Pressed(keys, key))
            {
                Session.Key(direction);
            }
        }

        if (Pressed(keys, Keys.F11))
        {
            var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            var size = Session.ToggleFullScreen(new SceneSize(display.Width, display.Height));
            graphics.IsFullScreen = Session.FullScreen;
            Apply(size, force: true);
        }
    }

    /// <summary>The middle button drags the map, the wheel zooms about the mouse or scrolls the open dialog; losing focus ends a drag (US7, US8).</summary>
    private void UpdateMouse(TimeSpan now)
    {
        var mouse = Mouse.GetState();
        var at = new Point2(mouse.X, mouse.Y);
        Session.DeskOpen = Beacons is { IsOpen: true };
        menu.Controller.Hover(at, Session.Size);
        UpdateClicks(mouse, at, now);
        if (!IsActive)
        {
            Session.FocusLost();
        }
        else if (mouse.MiddleButton == ButtonState.Pressed && lastMiddle == ButtonState.Released)
        {
            Session.BeginDrag(MouseButton.Middle, at);
        }
        else if (mouse.MiddleButton == ButtonState.Released)
        {
            Session.EndDrag();
        }
        else
        {
            Session.DragTo(at);
        }

        lastMiddle = mouse.MiddleButton;
        if (wheelSteps.Take(mouse.ScrollWheelValue) is not 0 and var steps)
        {
            if (menu.Controller.IsOpen)
            {
                menu.Do(menu.Controller.Wheel(steps));
            }
            else
            {
                Session.Wheel(steps, at);
            }
        }
    }

    /// <summary>
    /// A left press and release at most 4 pixels apart is a click: on the menu button or the open dialog it goes to the
    /// menu (a second one within 400 ms at the same place is a double-click), otherwise to the beacons (006 FR-017).
    /// </summary>
    private void UpdateClicks(MouseState mouse, Point2 at, TimeSpan now)
    {
        if (mouse.LeftButton == ButtonState.Pressed && lastButton == ButtonState.Released)
        {
            pressedAt = at;
        }
        else if (mouse.LeftButton == ButtonState.Released && lastButton == ButtonState.Pressed && IsActive && Scene.Beacons.IsClick(pressedAt, at))
        {
            Click(at, now);
        }

        lastButton = mouse.LeftButton;
    }

    private void Click(Point2 at, TimeSpan now)
    {
        var size = Session.Size;
        if (!menu.Controller.IsOpen && !Scene.Menu.MenuLayout.Button(size).Contains(at))
        {
            Beacons?.Click(Session.Scene, Session.Camera, at, size);
            return;
        }

        var isDouble = lastClick is { } last && now - last.At <= DoubleClickTime && Scene.Beacons.IsClick(last.Where, at);
        lastClick = isDouble ? null : (now, at);
        menu.Do(isDouble ? menu.Controller.DoubleClick(at, size) : menu.Controller.Click(at, size));
    }

    /// <summary>B, Shift+B, Enter and Escape go to the beacons (006 US6, FR-020).</summary>
    private void UpdateBeacons(KeyboardState keys, TimeSpan now)
    {
        if (Beacons is not { } beacons)
        {
            return;
        }

        var shift = keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift);
        foreach (var key in new[] { Keys.B, Keys.Enter, Keys.Escape })
        {
            if (Pressed(keys, key) && Desk.BeaconController.KeyFor(key, shift) is { } beaconKey)
            {
                beacons.Key(beaconKey, Session.Scene);
            }
        }

        beacons.Update(now);
    }

    protected override void Draw(GameTime gameTime)
    {
        var mouse = Mouse.GetState();
        var point = new Point2(mouse.X, mouse.Y);
        var session = Session;
        var scene = IsActive ? session.SceneAt(point) : session.Scene;
        GraphicsDevice.Clear(Color.Black);
        PrimitiveRenderer.Draw(GraphicsDevice, Beacons?.Map(scene) ?? scene, session.Camera);
        if (Beacons is { IsOpen: true } beacons)
        {
            PrimitiveRenderer.Draw(GraphicsDevice, beacons.Panel(session.Size), Camera.Default);
        }

        base.Draw(gameTime);
    }
}
