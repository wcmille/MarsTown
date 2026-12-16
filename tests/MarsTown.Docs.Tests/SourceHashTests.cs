namespace MarsTown.Docs.Tests;

public sealed class SourceHashTests
{
    [Fact]
    public void Hash_is_lowercase_sha256_hex_of_the_utf8_text()
    {
        // SHA-256 of "abc", a published test vector.
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", SourceHash.Of("abc"));
    }

    [Fact]
    public void Crlf_cr_and_lf_line_endings_give_the_same_hash()
    {
        var lf = SourceHash.Of("# Title\n\ntext\n");

        Assert.Equal(lf, SourceHash.Of("# Title\r\n\r\ntext\r\n"));
        Assert.Equal(lf, SourceHash.Of("# Title\r\rtext\r"));
    }

    [Theory]
    [InlineData("# Title\n\ntext.\n")]
    [InlineData("# Title\n\ntext\n\n")]
    [InlineData("# title\n\ntext\n")]
    [InlineData("")]
    public void Any_text_change_changes_the_hash(string changed)
    {
        Assert.NotEqual(SourceHash.Of("# Title\n\ntext\n"), SourceHash.Of(changed));
    }

    [Fact]
    public void The_marker_written_into_a_page_reads_back_as_the_same_hash()
    {
        var hash = SourceHash.Of("text");
        var html = $"<html>\n<head>\n{SourceHash.Marker(hash)}\n</head>\n<body></body>\n</html>\n";

        Assert.Equal($"<meta name=\"marstown-source-sha256\" content=\"{hash}\">", SourceHash.Marker(hash));
        Assert.Equal(hash, SourceHash.ReadMarker(html));
    }

    [Theory]
    [InlineData("<html><head></head><body></body></html>")]
    [InlineData("")]
    [InlineData("<meta name=\"marstown-source-sha256\" content=\"\">")]
    public void A_page_without_a_marker_has_no_recorded_hash(string html)
    {
        Assert.Null(SourceHash.ReadMarker(html));
    }
}
