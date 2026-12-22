using MarsTown.Presence;
using MarsTown.Scene;
using MarsTown.Scene.Menu;

namespace MarsTown.Game;

/// <summary>The colony JSON and history events JSON read at one moment, and feature 8's farm when there is one.</summary>
public sealed record ColonySnapshot(string Colony, string Events)
{
    public FarmLayer? Farm { get; init; }

    private (string Json, ColonyView View)? view;
    private (string Json, IReadOnlyList<TickerEvent> Events)? history;

    /// <summary>The colony JSON read, parsed once for the source's farm and the session (performance).</summary>
    public ColonyView View => view is { } v && ReferenceEquals(v.Json, Colony) ? v.View : (view = (Colony, ColonyReader.Read(Colony))).Value.View;

    /// <summary>The history events JSON read, parsed once for the ticker and the sound code (performance).</summary>
    public IReadOnlyList<TickerEvent> History => history is { } h && ReferenceEquals(h.Json, Events) ? h.Events : (history = (Events, Ticker.Read(Events))).Value.Events;

    /// <summary>Snapshots are equal by their JSON and farm; the parsed forms are only kept.</summary>
    public bool Equals(ColonySnapshot? other) =>
        other is not null && Colony == other.Colony && Events == other.Events && Equals(Farm, other.Farm);

    public override int GetHashCode() => HashCode.Combine(Colony, Events, Farm);
}

/// <summary>
/// The window's state: the camera and the latest scene. The scene is rebuilt from the source every
/// <see cref="RefreshEvery"/> and when the window gains focus; the session keeps no colony state of its own (FR-001).
/// </summary>
public sealed class MapSession
{
    public static readonly TimeSpan RefreshEvery = TimeSpan.FromSeconds(2);

    private readonly Func<ColonySnapshot>? source;
    private readonly string? notAProject;
    private readonly Func<PresenceSnapshot>? presence;
    private readonly List<Scene.TickerLine> presenceLines = [];
    private readonly List<Scene.TickerLine> notes = [];
    private readonly SceneCache scenes = new();
    private PresenceSnapshot? previousPresence;
    private TimeSpan? lastBuilt;
    private IReadOnlyList<Scene.TickerLine> lastTicker = [];
    private FarmLayer? lastFarm;
    private string? lastColony;
    private string lastEvents = "";
    private MenuState? menu;
    private string? folder;
    private Store.IClock clock = new Store.SystemClock();
    private bool goneNoted;
    private bool showRotateButtons;
    private bool resized;
    private DateTimeOffset drawnAt;
    private Task<(ColonySnapshot Snapshot, PresenceSnapshot? Presence)>? pending;
    private bool readWanted;

    public MapSession(Func<ColonySnapshot> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        this.source = source;
    }

    /// <summary>A session that also reads presence snapshots (feature 005) for the ticker's arrival, departure and expiry lines.</summary>
    public MapSession(Func<ColonySnapshot> source, Func<PresenceSnapshot> presence)
        : this(source)
    {
        ArgumentNullException.ThrowIfNull(presence);
        this.presence = presence;
    }

    /// <summary>A session whose walking figures are drawn by <paramref name="clock"/> (005 FR-024).</summary>
    public MapSession(Func<ColonySnapshot> source, Store.IClock clock)
        : this(source)
    {
        ArgumentNullException.ThrowIfNull(clock);
        this.clock = clock;
    }

    private MapSession(string notAProject) => this.notAProject = notAProject;

    public Camera Camera { get; private set; } = Camera.Default;

    public ColonyView View { get; private set; } = ColonyView.Empty;

    public Scene.Scene Scene { get; private set; } = SceneBuilder.Build(ColonyView.Empty, []);

    /// <summary>A session on a project folder, read through 003's model; a folder without specs/ shows only the plain message (FR-009).</summary>
    public static MapSession ForFolder(string folder) => ForFolder(folder, new Store.SystemClock());

    /// <summary>As <see cref="ForFolder(string)"/>, with the clock presence is measured by (feature 005).</summary>
    public static MapSession ForFolder(string folder, Store.IClock clock) =>
        ForFolder(folder, clock, locate: Store.RepositoryLocator.TryLocate);

    /// <summary>As above with the folder's repository already located (null: none), so it is not located again (performance).</summary>
    public static MapSession ForFolder(string folder, Store.IClock clock, Store.RepositoryInfo? repository) =>
        ForFolder(folder, clock, locate: _ => repository);

    private static MapSession ForFolder(string folder, Store.IClock clock, Func<string, Store.RepositoryInfo?> locate)
    {
        ArgumentNullException.ThrowIfNull(clock);
        var message = FolderCheck.Check(folder, Colony.Sources.SpecLayout.HasSpecs);
        if (message is not null)
        {
            return new MapSession(message) { clock = clock };
        }

        var source = new FolderSource(folder, clock, locate(folder), new Aliens.GitMainHistory(folder));
        var session = source.HasPresence ? new MapSession(source.Colony, source.Presence) : new MapSession(source.Colony);
        session.folder = folder;
        session.clock = clock;
        return session;
    }

    /// <summary>
    /// Reads the colony and rebuilds the scene when it is due or the window just gained focus; true when it did. Between
    /// reads the scene is redrawn while a figure is walking, so that it follows the clock (005 FR-024).
    /// </summary>
    /// <remarks>
    /// The read runs on <see cref="Work"/> (performance G1): an update starts it and a later one applies it, on the game
    /// thread, so the scene needs no lock. One read at most is in flight; a focus meanwhile reads again once it is in.
    /// </remarks>
    public bool Update(TimeSpan now, bool focused)
    {
        var applied = TakeRead();
        readWanted |= focused;
        if (pending is not null || (lastBuilt is TimeSpan last && now - last < RefreshEvery && !readWanted))
        {
            // A new window size needs only a new scene, not a new read (git, SQLite).
            if (!applied && (resized || SceneBuilder.WalksAfter(View, drawnAt)))
            {
                Rebuild();
            }

            return applied;
        }

        lastBuilt = now;
        readWanted = false;
        if (source is null)
        {
            Reads++;
            View = ColonyView.Empty with { Refusal = notAProject };
            (lastTicker, lastFarm) = ([], null);
            Rebuild();
            return true;
        }

        if (folder is not null && !Directory.Exists(folder))
        {
            Reads++;
            NoteGone();
            return applied;
        }

        var read = source;
        var readPresence = presence;
        pending = Work.Run(() =>
        {
            var snapshot = read();
            var next = readPresence?.Invoke();

            // Parsed here, off the game thread; the snapshot keeps the parsed forms.
            _ = snapshot.View;
            _ = snapshot.History;
            return (snapshot, next);
        });
        return TakeRead() || applied;
    }

    /// <summary>Applies the read in flight when it has finished; true when it did. A failed read throws here, on the game thread.</summary>
    private bool TakeRead()
    {
        if (pending is not { IsCompleted: true } done)
        {
            return false;
        }

        pending = null;
        var (snapshot, next) = done.GetAwaiter().GetResult();
        Apply(snapshot, next);
        return true;
    }

    private void Apply(ColonySnapshot snapshot, PresenceSnapshot? next)
    {
        Reads++;
        var presenceChanged = next is not null && ReadPresence(next);
        if (lastColony == snapshot.Colony && lastEvents == snapshot.Events && Equals(lastFarm, snapshot.Farm)
            && !presenceChanged && !resized && !SceneBuilder.WalksAfter(View, drawnAt))
        {
            // Nothing new since the last read: the scene stays as it is.
            return;
        }

        (lastColony, lastEvents) = (snapshot.Colony, snapshot.Events);
        LastColony = snapshot.Colony;
        (View, LastHistory) = (snapshot.View, snapshot.History);
        (lastTicker, lastFarm) = (Ticker.Compose(View, LastHistory), snapshot.Farm);
        Rebuild();
    }

    /// <summary>The open folder is gone (016 US6 sc.5): the last picture stays and the ticker says so once.</summary>
    private void NoteGone()
    {
        if (!goneNoted)
        {
            goneNoted = true;
            AddNote(Projects.Settings.MenuLogLines.Gone(Projects.Settings.MenuLogLines.NameOf(folder!)));
        }
    }

    /// <summary>The scene from the last read colony, ticker and farm, with the notes and the menu as they are now.</summary>
    private void Rebuild()
    {
        resized = false;
        drawnAt = clock.UtcNow;
        Scene = scenes.Build(View, WithPresence(lastTicker), lastFarm, MarsTown.Scene.Sprites.EmptySpriteSet.Instance, Size, new SceneOptions { ProjectMenu = menu, View = Heading, RotateButtons = ShowRotateButtons, At = drawnAt, Sound = sound });
    }

    /// <summary>
    /// Diffs the new presence snapshot with the previous one and keeps the lines (FR-014). The previous snapshot is
    /// kept here, in the UI, not in the presence library (research R8).
    /// </summary>
    private bool ReadPresence(PresenceSnapshot next)
    {
        var added = false;
        if (previousPresence is not null)
        {
            var at = Store.ColonyStore.FormatTime(next.At);
            var count = presenceLines.Count;
            presenceLines.AddRange(TickerLines.Diff(previousPresence, next).Select(l => new Scene.TickerLine(l.Source, at, l.Text, false)));
            added = presenceLines.Count > count;
            if (presenceLines.Count > Ticker.MaxLines)
            {
                presenceLines.RemoveRange(0, presenceLines.Count - Ticker.MaxLines);
            }
        }

        previousPresence = next;
        return added;
    }

    /// <summary>The ticker lines with the presence lines among them by time; lines without a time (warnings) stay first.</summary>
    private IReadOnlyList<Scene.TickerLine> WithPresence(IReadOnlyList<Scene.TickerLine> lines) =>
        presenceLines.Count + notes.Count == 0 ? lines : [.. lines.Concat(presenceLines).Concat(notes).OrderBy(l => l.Time, StringComparer.Ordinal).TakeLast(Ticker.MaxLines)];

    /// <summary>The view the map is drawn in, 0 to 7 (FR-031); not remembered between launches.</summary>
    public int Heading { get; private set; }

    /// <summary>True in the window: the rotate buttons are drawn and take clicks (FR-032).</summary>
    public bool ShowRotateButtons
    {
        get => showRotateButtons;
        set
        {
            if (showRotateButtons != value)
            {
                showRotateButtons = value;
                Rebuild();
            }
        }
    }

    /// <summary>A click on a rotate button turns one step; false when the click is not for a button.</summary>
    public bool ClickRotate(Point2 at)
    {
        var step = RotateStepAt(at);
        if (step == 0)
        {
            return false;
        }

        Rotate(step);
        return true;
    }

    /// <summary>The step of the rotate button under <paramref name="at"/>, 0 when there is none to press.</summary>
    private int RotateStepAt(Point2 at) => ShowRotateButtons && !DeskOpen && !MenuOpen ? RotateButtons.At(at, Size) : 0;

    /// <summary>Turns the town by <paramref name="steps"/> of 45 degrees, clockwise when positive; nothing under the dialog or the desk.</summary>
    public void Rotate(int steps)
    {
        if (!DeskOpen && !MenuOpen)
        {
            Heading = (Heading + steps) & 7;
            Rebuild();
            Camera = Limited(Camera);
        }
    }

    /// <summary>An arrow key pans one step, within the pan limit (FR-018); nothing under the dialog or the desk.</summary>
    public void Key(Direction direction)
    {
        if (!DeskOpen && !MenuOpen)
        {
            Camera = Limited(Camera.Pan(direction));
        }
    }

    /// <summary>Wheel steps about the screen center, as before the mouse position was known; the window uses <see cref="Wheel(int, Point2)"/>.</summary>
    public void Wheel(int steps)
    {
        if (!DeskOpen && !MenuOpen)
        {
            Camera = Limited(Camera.Zoom(steps));
        }
    }

    /// <summary>The smallest window the map is drawn in (US11, D8).</summary>
    public static readonly SceneSize MinimumSize = new(640, 480);

    /// <summary>The window's size in back-buffer pixels; the scene is built at it (US11). Starts at 1280 by 720 (D10).</summary>
    public SceneSize Size { get; private set; } = SceneSize.Default;

    /// <summary>True while the window is full screen (F11, D9).</summary>
    public bool FullScreen { get; private set; }

    private SceneSize windowed = SceneSize.Default;

    /// <summary>The window became <paramref name="width"/> by <paramref name="height"/>: held at the minimum, a zero size (minimized) ignored; returns the size to use.</summary>
    public SceneSize Resize(int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            return Size;
        }

        var size = new SceneSize(Math.Max(width, MinimumSize.Width), Math.Max(height, MinimumSize.Height));
        if (size != Size)
        {
            Camera = Camera.Resize(Size.MapArea, size.MapArea);
            Size = size;
            resized = true;
        }

        if (!FullScreen)
        {
            windowed = size;
        }

        return size;
    }

    /// <summary>F11: full screen at <paramref name="display"/>, or back to the remembered windowed size; returns the size to use.</summary>
    public SceneSize ToggleFullScreen(SceneSize display)
    {
        var back = windowed;
        FullScreen = !FullScreen;
        return Resize(FullScreen ? display.Width : back.Width, FullScreen ? display.Height : back.Height);
    }

    /// <summary>Takes the window's size and full-screen state from the session this one replaces (016 switch); the camera stays at its default.</summary>
    public void TakeWindowFrom(MapSession old)
    {
        ArgumentNullException.ThrowIfNull(old);
        Resize(old.Size.Width, old.Size.Height);
        (FullScreen, windowed) = (old.FullScreen, old.windowed);
    }

    /// <summary>True while the colony center desk is open: the map ignores drags, the wheel and hover (D3).</summary>
    public bool DeskOpen { get; set; }

    /// <summary>True while a middle-button drag is in progress.</summary>
    public bool IsDragging => dragFrom is not null;

    private Point2? dragFrom;

    /// <summary>A button pressed on the map; only the middle button starts a drag (FR-017).</summary>
    public void BeginDrag(MouseButton button, Point2 at) =>
        dragFrom = button == MouseButton.Middle && !DeskOpen && !MenuOpen ? at : null;

    /// <summary>The mouse moved during a drag: the map follows it, within the pan limit.</summary>
    public void DragTo(Point2 at)
    {
        if (dragFrom is Point2 from && !DeskOpen && !MenuOpen)
        {
            Camera = Limited(Camera.Drag(from, at));
            dragFrom = at;
        }
    }

    public void EndDrag() => dragFrom = null;

    /// <summary>The window lost focus: a drag in progress ends.</summary>
    public void FocusLost() => dragFrom = null;

    /// <summary>Wheel steps about the mouse (FR-019).</summary>
    public void Wheel(int steps, Point2 mouse)
    {
        if (!DeskOpen && !MenuOpen)
        {
            Camera = Camera.ZoomAt(steps, mouse, Scene);
        }
    }

    private Camera Limited(Camera camera) => Scene.BoardBounds is Bounds board ? camera.Limit(board, Scene.MapArea) : camera;

    /// <summary>
    /// The scene as drawn with the mouse at <paramref name="mouse"/> (screen pixels): the label of the object under it and
    /// its tooltip chip, if any (US9); nothing while dragging, over the ticker, outside the window or with the desk open (D3).
    /// </summary>
    public Scene.Scene SceneAt(Point2 mouse)
    {
        if (sound is not null && !IsDragging && !DeskOpen && !MenuOpen && SoundControl.Box(Size).Contains(mouse))
        {
            return Scene with { Primitives = [.. Scene.Primitives, .. SoundControl.Draw(sound, Size, hover: true)] };
        }

        if (IsDragging || DeskOpen || MenuOpen || !Scene.MapArea.Contains(mouse))
        {
            return Scene;
        }

        if (RotateStepAt(mouse) is not 0 and var step)
        {
            return Scene with { Primitives = [.. Scene.Primitives, .. RotateButtons.Draw(Size, step)] };
        }

        var world = Camera.ToWorld(mouse);
        var hovered = Scene.WithHover(Hover.ObjectAt(Scene, world));
        return Hover.Chip(Scene, View, world) is string chip
            ? hovered with { Primitives = [.. hovered.Primitives, .. Tooltip.Primitives(chip, mouse, Size.Width)] }
            : hovered;
    }

    /// <summary>The project menu drawn with the scene (016 FR-024); null draws none. A new value redraws the scene at once.</summary>
    public MenuState? Menu
    {
        get => menu;
        set
        {
            if (!Equals(menu, value))
            {
                menu = value;
                Rebuild();
            }
        }
    }

    /// <summary>True while the project dialog is open: the map ignores hover, drags and the wheel (016 FR-004).</summary>
    public bool MenuOpen => menu is { Mode: not MenuMode.Closed };

    /// <summary>Adds a line from Watney to the ticker, at the clock's time (016 FR-023), and redraws.</summary>
    public void AddNote(string text)
    {
        notes.Add(new Scene.TickerLine(Ticker.Watney, Store.ColonyStore.FormatTime(clock.UtcNow), text, true));
        if (notes.Count > Ticker.MaxLines)
        {
            notes.RemoveAt(0);
        }

        Rebuild();
    }

    /// <summary>Runs the colony reads: at once by default; the window runs them in the background (performance).</summary>
    public IWorkRunner Work { get; set; } = InlineWork.Instance;

    /// <summary>How many times the colony was read; the sound code decides once per read (015).</summary>
    public int Reads { get; private set; }

    /// <summary>The history events of the last read, for the sound code (015); none before any.</summary>
    public IReadOnlyList<TickerEvent> LastHistory { get; private set; } = [];

    /// <summary>The colony JSON of the last read, desk section included, for the open beacon panel (006 US6); empty before any.</summary>
    public string LastColony { get; private set; } = "";

    /// <summary>The sound control drawn at the right end of the ticker (015 D5); null draws none. A new value redraws the scene.</summary>
    public SoundControlState? Sound
    {
        get => sound;
        set
        {
            if (!Equals(sound, value))
            {
                sound = value;
                Rebuild();
            }
        }
    }

    private SoundControlState? sound;

    /// <summary>The full name under a screen point, for the tooltip.</summary>
    public string? HoverAt(Point2 screen) =>
        IsDragging || DeskOpen || MenuOpen || !Scene.MapArea.Contains(screen) || RotateStepAt(screen) != 0
            ? null
            : Hover.At(Scene, View, Camera.ToWorld(screen));
}
