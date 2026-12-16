using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace MarsTown.Docs;

/// <summary>The hash of a page's Markdown, and the marker that records it in the mirror page.</summary>
public static partial class SourceHash
{
    public const string MarkerName = "marstown-source-sha256";

    /// <summary>Lowercase hex SHA-256 of the UTF-8 text with CRLF and CR changed to LF.</summary>
    public static string Of(string markdown)
    {
        var normalized = markdown.Replace("\r\n", "\n").Replace('\r', '\n');
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
    }

    public static string Marker(string hash) => $"<meta name=\"{MarkerName}\" content=\"{hash}\">";

    /// <summary>The hash recorded in a mirror page, or null if the page has no marker.</summary>
    public static string? ReadMarker(string html)
    {
        var match = MarkerPattern().Match(html);
        return match.Success ? match.Groups[1].Value : null;
    }

    [GeneratedRegex("<meta name=\"marstown-source-sha256\" content=\"([0-9a-f]+)\">")]
    private static partial Regex MarkerPattern();
}
