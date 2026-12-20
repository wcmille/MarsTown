using MarsTown.Colony.Sources;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Floyd;

public sealed class SpecReaderMissingFolderTests
{
    [Fact]
    public void ReadAll_and_FindFolder_handle_a_folder_without_specs_directory()
    {
        using var fixture = new ColonyFixture(git: false);

        Assert.Empty(SpecReader.ReadAll(fixture.Folder));
        Assert.Null(SpecReader.FindFolder(fixture.Folder, "001-a"));
    }
}
