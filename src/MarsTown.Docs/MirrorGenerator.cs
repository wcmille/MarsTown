namespace MarsTown.Docs;

/// <summary>Writes the HTML mirror of each documentation tree under a docs folder.</summary>
public sealed class MirrorGenerator
{
    public GenerateResult Generate(string docsRoot) => new([], [], [], []);
}
