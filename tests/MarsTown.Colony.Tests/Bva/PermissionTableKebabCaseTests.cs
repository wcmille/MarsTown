using MarsTown.Colony.Permissions;

namespace MarsTown.Colony.Tests.Bva;

public sealed class PermissionTableKebabCaseTests
{
    // Boundary: the end of the name. A kebab-case name followed by a trailing newline is not kebab-case, but the
    // pattern's '$' also matches before a final '\n', so Register accepts it instead of throwing as documented.
    [Fact]
    public void A_name_with_a_trailing_newline_is_not_kebab_case_and_is_refused()
    {
        var table = PermissionTable.Default;

        Assert.Throws<ArgumentException>(() => table.Register("build-house\n", [Actor.Commander], "feature 99"));
        Assert.Null(table.Find("build-house\n"));
    }
}
