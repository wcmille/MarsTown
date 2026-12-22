using System.Text;

namespace MarsTown.Docs;

/// <summary>Turns Markdown into the body of an HTML page.</summary>
public interface IMarkdownConverter
{
    /// <summary>
    /// The HTML body for <paramref name="markdown"/>; each link target goes through <paramref name="rewriteHref"/> and
    /// each image path through <paramref name="rewriteSrc"/>.
    /// </summary>
    string ToBody(string markdown, Func<string, string> rewriteHref, Func<string, string> rewriteSrc);
}

/// <summary>
/// The Markdown subset the documentation trees use (research R1): ATX headings, paragraphs, bullet and numbered lists,
/// emphasis, strong, inline code, fenced code, links and images (FR-017). A table passes through as a preformatted
/// block. Text is escaped.
/// </summary>
public sealed class MarkdownConverter : IMarkdownConverter
{
    public string ToBody(string markdown, Func<string, string> rewriteHref, Func<string, string> rewriteSrc)
    {
        var lines = markdown.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var body = new BlockWriter(new InlineWriter(rewriteHref, rewriteSrc));
        for (var i = 0; i < lines.Length; i++)
        {
            if (BlockWriter.IsFence(lines[i]))
            {
                i = body.Fence(lines, i);
            }
            else
            {
                body.Line(lines[i]);
            }
        }

        return body.Finish();
    }
}

/// <summary>Converts the inline Markdown of one block: code spans, images, links, strong and emphasis.</summary>
internal sealed class InlineWriter(Func<string, string> rewriteHref, Func<string, string> rewriteSrc)
{
    public string Convert(string text)
    {
        var sb = new StringBuilder(text.Length);
        var i = 0;
        while (i < text.Length)
        {
            i = Next(text, i, sb);
        }

        return sb.ToString();
    }

    private int Next(string text, int i, StringBuilder sb) => text[i] switch
    {
        '`' => Span(text, i, "`", "code", sb, raw: true),
        '!' when i + 1 < text.Length && text[i + 1] == '[' => Image(text, i, sb),
        '[' => Link(text, i, sb),
        '*' when i + 1 < text.Length && text[i + 1] == '*' => Span(text, i, "**", "strong", sb, raw: false),
        '*' => Span(text, i, "*", "em", sb, raw: false),
        _ => Literal(text[i].ToString(), i + 1, sb),
    };

    private int Span(string text, int i, string marker, string tag, StringBuilder sb, bool raw)
    {
        var start = i + marker.Length;
        var end = raw ? text.IndexOf(marker, start, StringComparison.Ordinal) : FindEmphasisClose(text, marker, start);
        if (end <= start)
        {
            return Literal(marker, start, sb);
        }

        var inner = text[start..end];
        sb.Append('<').Append(tag).Append('>')
            .Append(raw ? Html.Escape(inner) : Convert(inner))
            .Append("</").Append(tag).Append('>');
        return end + marker.Length;
    }

    /// <summary>
    /// The closing marker of an emphasis that opens at <paramref name="start"/>, or -1: the text must not start with a
    /// space and the closing marker must not follow one, so <c>2 * 3</c> stays text.
    /// </summary>
    private static int FindEmphasisClose(string text, string marker, int start)
    {
        if (start >= text.Length || char.IsWhiteSpace(text[start]))
        {
            return -1;
        }

        var end = NextMarker(text, marker, start);
        while (end > start && char.IsWhiteSpace(text[end - 1]))
        {
            end = NextMarker(text, marker, end + marker.Length);
        }

        return end;
    }

    /// <summary>
    /// The next <paramref name="marker"/> at or after <paramref name="from"/>; for <c>*</c>, a <c>**</c> pair opens or
    /// closes strong text inside and is skipped; for <c>**</c>, a <c>***</c> run ends with the outer strong marker.
    /// </summary>
    private static int NextMarker(string text, string marker, int from)
    {
        var at = IndexOutsideCode(text, marker, from);
        if (marker == "**")
        {
            while (at >= 0 && at + 2 < text.Length && text[at + 2] == '*')
            {
                at++;
            }

            return at;
        }

        while (marker == "*" && at >= 0 && at + 1 < text.Length && text[at + 1] == '*')
        {
            var next = at + 2;
            while (next < text.Length && text[next] == '*')
            {
                next++;
            }

            at = IndexOutsideCode(text, marker, next);
        }

        return at;
    }

    /// <summary>The next <paramref name="marker"/> at or after <paramref name="from"/> that is not inside a code span, or -1.</summary>
    private static int IndexOutsideCode(string text, string marker, int from)
    {
        for (var i = from; i < text.Length; i++)
        {
            if (text[i] == '`' && text.IndexOf('`', i + 1) is var close and > 0)
            {
                i = close;
            }
            else if (string.CompareOrdinal(text, i, marker, 0, marker.Length) == 0)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>The index of the <c>](</c> that closes the link text starting at <paramref name="start"/>, tracking nested brackets, or -1 if its closing <c>]</c> is not followed by <c>(</c>.</summary>
    private static int TextEnd(string text, int start)
    {
        var depth = 0;
        for (var i = start; i < text.Length; i++)
        {
            if (text[i] == '[')
            {
                depth++;
            }
            else if (text[i] == ']')
            {
                if (depth == 0)
                {
                    return i + 1 < text.Length && text[i + 1] == '(' ? i : -1;
                }

                depth--;
            }
        }

        return -1;
    }

    /// <summary>The index of the <c>)</c> that closes the link or image target starting at <paramref name="start"/>, tracking balanced parentheses, or -1.</summary>
    private static int TargetEnd(string text, int start)
    {
        var depth = 0;
        for (var i = start; i < text.Length; i++)
        {
            if (text[i] == '(')
            {
                depth++;
            }
            else if (text[i] == ')')
            {
                if (depth == 0)
                {
                    return i;
                }

                depth--;
            }
        }

        return -1;
    }

    /// <summary>
    /// The <c>](</c> after the bracketed text that starts at <paramref name="textStart"/> and the <c>)</c> that closes the
    /// target, or null when either is missing.
    /// </summary>
    private static (int Middle, int End)? Bracketed(string text, int textStart)
    {
        var middle = TextEnd(text, textStart);
        var end = middle < 0 ? -1 : TargetEnd(text, middle + 2);
        return end < 0 ? null : (middle, end);
    }

    private int Link(string text, int i, StringBuilder sb)
    {
        if (Bracketed(text, i + 1) is not (var middle, var end))
        {
            return Literal("[", i + 1, sb);
        }

        var href = rewriteHref(text[(middle + 2)..end].Trim());
        sb.Append("<a href=\"").Append(Html.Escape(href)).Append("\">")
            .Append(Convert(text[(i + 1)..middle]))
            .Append("</a>");
        return end + 1;
    }

    /// <summary><c>![alt](path)</c> as an <c>img</c>: the alt text is kept as plain text, the path goes through the image rewriter.</summary>
    private int Image(string text, int i, StringBuilder sb)
    {
        if (Bracketed(text, i + 2) is not (var middle, var end))
        {
            return Literal("!", i + 1, sb);
        }

        var src = rewriteSrc(text[(middle + 2)..end].Trim());
        sb.Append("<img src=\"").Append(Html.Escape(src)).Append("\" alt=\"")
            .Append(Html.Escape(text[(i + 2)..middle]))
            .Append("\">");
        return end + 1;
    }

    private static int Literal(string text, int next, StringBuilder sb)
    {
        sb.Append(Html.Escape(text));
        return next;
    }
}
