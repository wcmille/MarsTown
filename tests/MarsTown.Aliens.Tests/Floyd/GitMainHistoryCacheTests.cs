using System.Collections.Concurrent;
using System.Reflection;

namespace MarsTown.Aliens.Tests.Floyd;

/// <summary>Thread-safety of <see cref="GitMainHistory"/>'s known-commits cache.</summary>
public sealed class GitMainHistoryCacheTests
{
    [Fact]
    public void Known_commit_cache_is_a_concurrent_dictionary()
    {
        var field = typeof(GitMainHistory).GetField("known", BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.NotNull(field);
        Assert.Equal(typeof(ConcurrentDictionary<string, byte>), field.FieldType);
    }
}
