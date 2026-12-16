using MarsTown.Colony.Registry;
using MarsTown.Scene;

namespace MarsTown.Game;

/// <summary>The marstown-game command (contracts/game-command.md).</summary>
public static class Program
{
    private const string Usage = "marstown-game: usage: marstown-game --render <colony.json> [--events <events.json>] [--sprites <folder>] <out.png> | --render-sheet <out.png> | <folder>";

    public static int Main(string[] args) => Run(args, Console.Error);

    public static int Run(string[] args, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(error);
        return args switch
        {
            ["--render", var colony, var output] => Render(colony, null, null, output, error),
            ["--render", var colony, "--events", var events, var output] => Render(colony, events, null, output, error),
            ["--render", var colony, "--sprites", var sprites, var output] => Render(colony, null, sprites, output, error),
            ["--render", var colony, "--events", var events, "--sprites", var sprites, var output] => Render(colony, events, sprites, output, error),
            ["--render-sheet", var output] => RenderSheet(output, error),
            [var folder] when !folder.StartsWith("--", StringComparison.Ordinal) => Open(folder),
            _ => Fail(error, Usage),
        };
    }

    private static int Render(string colonyFile, string? eventsFile, string? spriteFolder, string output, TextWriter error)
    {
        if (!TryRead(colonyFile, error, out var colony))
        {
            return 2;
        }

        var events = "";
        if (eventsFile is not null && !TryRead(eventsFile, error, out events))
        {
            return 2;
        }

        if (spriteFolder is not null && !Directory.Exists(spriteFolder))
        {
            error.WriteLine($"marstown-game: cannot read sprite folder {spriteFolder}");
            return 2;
        }

        var view = ColonyReader.Read(colony);
        Scene.Sprites.ISpriteSet sprites = spriteFolder is null ? Scene.Sprites.EmptySpriteSet.Instance : new Scene.Sprites.FolderSpriteSet(spriteFolder);
        var scene = SceneBuilder.Build(view, Ticker.Compose(view, Ticker.Read(events)), null, sprites);
        return TryWrite(output, SceneImage.Png(scene), error) ? 0 : 2;
    }

    /// <summary>The sample sheet of every map-object kind in 003's registry (FR-012).</summary>
    private static int RenderSheet(string output, TextWriter error)
    {
        return TryWrite(output, SceneImage.Png(SampleSheet.Build(ObjectKinds.All)), error) ? 0 : 2;
    }

    /// <summary>Opens the window on a project folder; a folder without specs/ shows the plain message (FR-009).</summary>
    private static int Open(string folder)
    {
        using var window = new MapWindow(MapSession.ForFolder(folder), Desk.DeskController.ForFolder(folder, new Store.SystemClock()));
        window.Run();
        return 0;
    }

    private static bool TryWrite(string output, byte[] bytes, TextWriter error)
    {
        try
        {
            File.WriteAllBytes(output, bytes);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            error.WriteLine($"marstown-game: cannot write {output}: {e.Message}");
            return false;
        }
    }

    private static bool TryRead(string path, TextWriter error, out string text)
    {
        try
        {
            text = File.ReadAllText(path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            error.WriteLine($"marstown-game: cannot read {path}: {e.Message}");
            text = "";
            return false;
        }
    }

    private static int Fail(TextWriter error, string message)
    {
        error.WriteLine(message);
        return 2;
    }
}
