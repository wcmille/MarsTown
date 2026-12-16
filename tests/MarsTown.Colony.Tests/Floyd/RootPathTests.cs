using MarsTown.Colony.Sources;

namespace MarsTown.Colony.Tests.Floyd;

public sealed class RootPathTests
{
    [Fact]
    public void A_drive_root_keeps_its_separator()
    {
        var root = Path.GetPathRoot(Path.GetFullPath("."))!;

        Assert.Equal(root, GitReader.NormalizePath(root));
    }
}
