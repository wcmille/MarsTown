using System.Diagnostics;
using MarsTown.Projects.Discovery;
using MarsTown.Projects.Tests.Harness;

namespace MarsTown.Projects.Tests;

/// <summary>016 T016 (FR-015, Edge Cases security): <see cref="ProjectDiscovery.Check"/> accepts only a direct child of the root.</summary>
public sealed class ProjectPathSafetyTests
{
    private const string Root = ProjectDiscoveryTests.Root;

    private readonly MemoryFileSystem fs = new();

    public ProjectPathSafetyTests()
    {
        fs.AddDirectory(Root);
        ProjectDiscoveryTests.Repo(fs, "Alpha");
        ProjectDiscoveryTests.Repo(fs, ".hidden");
        fs.AddDirectory(@"C:\Windows\specs");
        fs.AddFile(@"C:\Windows\.git\HEAD", "ref");
    }

    [Theory]
    [InlineData(@"C:\GitProjects\..\Windows")]
    [InlineData(@"C:\GitProjects\Alpha\specs")]
    [InlineData(@"C:\GitProjects\")]
    [InlineData(@"C:\GitProjects")]
    [InlineData(@"\\server\share\x")]
    [InlineData(@"C:\GitProjects\Alpha:stream")]
    [InlineData(@"C:\GitProjects\Alpha.")]
    [InlineData(@"C:\GitProjects\Alpha ")]
    [InlineData(@"C:\GitProjects\.hidden")]
    [InlineData(@"D:\GitProjects\Alpha")]
    [InlineData(@"GitProjects\Alpha")]
    [InlineData(@"Alpha")]
    [InlineData("")]
    [InlineData(@"C:\GitProjects\Alpha\..\Alpha")]
    [InlineData(@"\\?\C:\GitProjects\Alpha")]
    public void A_path_that_is_not_a_direct_child_of_the_root_is_refused(string path)
    {
        Assert.Null(ProjectDiscovery.Check(Root, path, fs));
    }

    [Fact]
    public void A_child_named_with_another_case_matches_the_root_ignoring_case()
    {
        var candidate = ProjectDiscovery.Check(Root, @"c:\gitprojects\Alpha", fs);

        Assert.NotNull(candidate);
        Assert.Equal("Alpha", candidate.Name);
        Assert.Equal(ProjectSetup.NeedsSetup, candidate.Setup);
    }

    [Fact]
    public void A_direct_child_that_is_not_a_repository_or_is_a_link_is_refused()
    {
        fs.AddDirectory(Path.Combine(Root, "Plain"));
        ProjectDiscoveryTests.Repo(fs, "Link");
        fs.ReparsePoints.Add(Path.Combine(Root, "Link"));

        Assert.Null(ProjectDiscovery.Check(Root, Path.Combine(Root, "Plain"), fs));
        Assert.Null(ProjectDiscovery.Check(Root, Path.Combine(Root, "Link"), fs));
        Assert.Null(ProjectDiscovery.Check(Root, Path.Combine(Root, "Gone"), fs));
    }
}

/// <summary>016 T017 (SC-007): 200 children are listed in memory in under 200 ms.</summary>
public sealed class ProjectDiscoveryPerformanceTests
{
    [Fact]
    public void Two_hundred_children_are_listed_in_under_200_ms()
    {
        var fs = new MemoryFileSystem();
        fs.AddDirectory(ProjectDiscoveryTests.Root);
        for (var i = 0; i < 200; i++)
        {
            ProjectDiscoveryTests.Repo(fs, $"project-{i:D3}", manifest: i % 2 == 0, database: i % 3 == 0);
        }

        ProjectDiscovery.Discover(ProjectDiscoveryTests.Root, fs);
        var watch = Stopwatch.StartNew();
        var result = ProjectDiscovery.Discover(ProjectDiscoveryTests.Root, fs);
        watch.Stop();

        Assert.Equal(200, result.Projects.Count);
        Assert.True(watch.ElapsedMilliseconds < 200, $"took {watch.ElapsedMilliseconds} ms");
    }
}
