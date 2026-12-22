using System.Text.RegularExpressions;

namespace MarsTown.Docs;

/// <summary>The generated HTML page around a converted body (contracts/mirror-page-format.md).</summary>
public static partial class MirrorPage
{
    private const string Style =
        "body { font-family: \"Segoe UI\", sans-serif; max-width: 48em; margin: 2em auto; padding: 0 1em; line-height: 1.5; color: #222; }\n" +
        "code, pre { font-family: Consolas, monospace; background: #f4f4f4; }\n" +
        "pre { padding: 0.5em; overflow-x: auto; }\n";

    /// <summary>The whole page: LF line endings, the source hash marker, the title and one inline style block.</summary>
    public static string Render(string title, string sourceHash, string body) =>
        "<!DOCTYPE html>\n" +
        "<html lang=\"en\">\n" +
        "<head>\n" +
        "<meta charset=\"utf-8\">\n" +
        SourceHash.Marker(sourceHash) + "\n" +
        "<title>" + Html.Escape(title) + "</title>\n" +
        "<style>\n" + Style + "</style>\n" +
        "</head>\n" +
        "<body>\n" +
        body +
        "</body>\n" +
        "</html>\n";

    /// <summary>The text of the first level-one heading, else <paramref name="fallback"/>.</summary>
    public static string TitleOf(string markdown, string fallback)
    {
        var openFence = 0;
        foreach (var line in markdown.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            if (openFence > 0)
            {
                if (BlockWriter.IsClosingFence(line, openFence))
                {
                    openFence = 0;
                }
            }
            else if (BlockWriter.IsFence(line))
            {
                openFence = BlockWriter.FenceLength(line);
            }
            else if (FirstHeading().Match(line) is { Success: true } match)
            {
                return match.Groups[1].Value.Trim();
            }
        }

        return fallback;
    }

    [GeneratedRegex(@"^#[ \t]+(.+?)(?:[ \t]+#+)?[ \t]*$", RegexOptions.Multiline)]
    private static partial Regex FirstHeading();
}
