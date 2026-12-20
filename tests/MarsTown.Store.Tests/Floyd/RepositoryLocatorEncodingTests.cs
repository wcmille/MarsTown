using System.Text;

namespace MarsTown.Store.Tests.Floyd;

public sealed class RepositoryLocatorEncodingTests
{
    [Fact]
    public void CreateGitStartInfo_uses_utf8_for_stdout_and_stderr()
    {
        var start = RepositoryLocator.CreateGitStartInfo(".", "rev-parse", "--show-toplevel");

        Assert.Equal(Encoding.UTF8, start.StandardOutputEncoding);
        Assert.Equal(Encoding.UTF8, start.StandardErrorEncoding);
    }
}
