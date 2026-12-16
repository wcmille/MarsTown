using MarsTown.Colony.Permissions;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Floyd;

public sealed class SpecStatusEditorTextTests
{
    [Fact]
    public void A_status_text_is_written_literally_even_when_it_holds_a_dollar_sign()
    {
        using var fixture = new ColonyFixture(git: false);
        fixture.WriteFile("specs/001-a/spec.md", "# A\r\n\r\n**Status**: Draft\r\n\r\nBody.\r\n");

        SpecStatusEditor.SetStatus(fixture.Folder, "001-a", Actor.Commander, "Planned $& done");

        Assert.Equal("# A\r\n\r\n**Status**: Planned $& done\r\n\r\nBody.\r\n", File.ReadAllText(Path.Combine(fixture.Folder, "specs", "001-a", "spec.md")));
    }
}
