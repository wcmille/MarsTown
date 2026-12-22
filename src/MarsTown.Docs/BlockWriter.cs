using System.Text.RegularExpressions;

namespace MarsTown.Docs;

/// <summary>Groups Markdown lines into blocks (headings, paragraphs, lists, tables, fenced code) and writes their HTML.</summary>
internal sealed partial class BlockWriter(InlineWriter inline)
{
    private readonly List<string> blocks = [];
    private readonly List<string> lines = [];
    private Kind open = Kind.None;

    private enum Kind
    {
        None,
        Paragraph,
        BulletList,
        NumberedList,
        Table,
    }

    public static bool IsFence(string line) => FenceLength(line) >= 3;

    /// <summary>Takes one line that is not a fence.</summary>
    public void Line(string line)
    {
        Match match;
        if (string.IsNullOrWhiteSpace(line))
        {
            Close();
        }
        else if ((match = Heading().Match(line)).Success)
        {
            Close();
            var level = match.Groups[1].Length;
            blocks.Add($"<h{level}>{inline.Convert(match.Groups[2].Value.Trim())}</h{level}>");
        }
        else if (ListItem(line) is (var list, var item))
        {
            Add(list, item);
        }
        else if (line.TrimStart().StartsWith('|'))
        {
            Add(Kind.Table, line);
        }
        else
        {
            Text(line.Trim());
        }
    }

    /// <summary>Writes the fenced code block that opens at <paramref name="start"/>; returns the index of its closing fence.</summary>
    public int Fence(string[] all, int start)
    {
        Close();
        var openLength = FenceLength(all[start]);
        var end = start + 1;
        while (end < all.Length && !IsClosingFence(all[end], openLength))
        {
            end++;
        }

        var code = string.Join("\n", all[(start + 1)..Math.Min(end, all.Length)]);
        blocks.Add($"<pre><code>{Html.Escape(code)}</code></pre>");
        return end;
    }

    /// <summary>The number of backticks that open <paramref name="line"/>.</summary>
    public static int FenceLength(string line)
    {
        var trimmed = line.TrimStart();
        var count = 0;
        while (count < trimmed.Length && trimmed[count] == '`')
        {
            count++;
        }

        return count;
    }

    /// <summary>True when <paramref name="line"/> closes a fence opened by <paramref name="openLength"/> backticks.</summary>
    public static bool IsClosingFence(string line, int openLength)
    {
        var trimmed = line.TrimStart();
        var length = FenceLength(trimmed);
        return length >= openLength && trimmed[length..].Trim().Length == 0;
    }

    public string Finish()
    {
        Close();
        return blocks.Count == 0 ? string.Empty : string.Join("\n", blocks) + "\n";
    }

    private void Text(string text)
    {
        if (open is Kind.BulletList or Kind.NumberedList)
        {
            lines[^1] += "\n" + text;
            return;
        }

        Add(Kind.Paragraph, text);
    }

    private void Add(Kind kind, string line)
    {
        if (open != kind)
        {
            Close();
            open = kind;
        }

        lines.Add(line);
    }

    private void Close()
    {
        switch (open)
        {
            case Kind.Paragraph:
                blocks.Add($"<p>{inline.Convert(string.Join("\n", lines))}</p>");
                break;
            case Kind.BulletList:
                blocks.Add(List("ul"));
                break;
            case Kind.NumberedList:
                blocks.Add(List("ol"));
                break;
            case Kind.Table:
                blocks.Add($"<pre>{Html.Escape(string.Join("\n", lines))}</pre>");
                break;
        }

        lines.Clear();
        open = Kind.None;
    }

    /// <summary>The list a bullet or numbered line belongs to and its item text, trimmed; null for any other line.</summary>
    private static (Kind List, string Item)? ListItem(string line)
    {
        foreach (var (kind, pattern) in new[] { (Kind.BulletList, Bullet()), (Kind.NumberedList, Numbered()) })
        {
            if (pattern.Match(line) is { Success: true } match)
            {
                return (kind, match.Groups[1].Value.Trim());
            }
        }

        return null;
    }

    private string List(string tag) =>
        $"<{tag}>\n{string.Concat(lines.Select(item => $"<li>{inline.Convert(item)}</li>\n"))}</{tag}>";

    [GeneratedRegex(@"^(#{1,6})[ \t]+(.*?)(?:[ \t]+#+)?[ \t]*$")]
    private static partial Regex Heading();

    [GeneratedRegex(@"^\s*[-*+][ \t]+(.*)$")]
    private static partial Regex Bullet();

    [GeneratedRegex(@"^\s*\d+[.)][ \t]+(.*)$")]
    private static partial Regex Numbered();
}
