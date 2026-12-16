using MarsTown.Scene;

namespace MarsTown.Game;

/// <summary>The marstown-game command (contracts/game-command.md).</summary>
public static class Program
{
    private const string Usage = "marstown-game: usage: marstown-game --render <colony.json> <out.png>";

    public static int Main(string[] args) => Run(args, Console.Error);

    public static int Run(string[] args, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(error);
        if (args is ["--render", var colonyFile, var output])
        {
            return Render(colonyFile, output, error);
        }

        error.WriteLine(Usage);
        return 2;
    }

    private static int Render(string colonyFile, string output, TextWriter error)
    {
        string json;
        try
        {
            json = File.ReadAllText(colonyFile);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            error.WriteLine($"marstown-game: cannot read {colonyFile}: {e.Message}");
            return 2;
        }

        var scene = SceneBuilder.Build(ColonyReader.Read(json));
        File.WriteAllBytes(output, SceneImage.Png(scene));
        return 0;
    }
}
