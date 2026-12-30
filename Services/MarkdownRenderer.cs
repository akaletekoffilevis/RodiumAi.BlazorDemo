using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace RodiumAi.BlazorDemo.Services;

public static class MarkdownRenderer
{
    public static string ToSafeHtml(string? markdown)
    {
        if (string.IsNullOrEmpty(markdown)) return "";

        var text = markdown.Replace("\r\n", "\n");
        var placeholders = new Dictionary<string, string>();
        var index = 0;

        // Extract fenced code blocks first.
        text = Regex.Replace(text, @"```([a-zA-Z0-9_-]*)\n([\s\S]*?)```", m =>
        {
            var lang = WebUtility.HtmlEncode(m.Groups[1].Value);
            var code = WebUtility.HtmlEncode(m.Groups[2].Value);
            var label = string.IsNullOrWhiteSpace(lang) ? "code" : lang;
            var html = $"<div class=\"code-block\"><div class=\"code-block-header\"><span>{label}</span><button type=\"button\" class=\"code-copy-btn\" data-copy=\"{WebUtility.HtmlEncode(m.Groups[2].Value)}\">Copy</button></div><pre><code>{code}</code></pre></div>";
            var key = $"@@CODE{index++}@@";
            placeholders[key] = html;
            return key;
        }, RegexOptions.Multiline);

        // Escape everything else.
        var sb = new StringBuilder();
        var lines = text.Split('\n');
        bool inUl = false, inOl = false, inPara = false;

        void CloseLists()
        {
            if (inUl) { sb.Append("</ul>"); inUl = false; }
            if (inOl) { sb.Append("</ol>"); inOl = false; }
        }
        void ClosePara()
        {
            if (inPara) { sb.Append("</p>"); inPara = false; }
        }

        for (int i = 0; i < lines.Length; i++)
        {
            var raw = lines[i];
            if (placeholders.ContainsKey(raw.Trim()))
            {
                ClosePara(); CloseLists();
                sb.Append(raw.Trim());
                continue;
            }

            var line = raw;
            if (string.IsNullOrWhiteSpace(line))
            {
                ClosePara(); CloseLists();
                continue;
            }

            var heading = Regex.Match(line, @"^(#{1,3})\s+(.*)$");
            if (heading.Success)
            {
                ClosePara(); CloseLists();
                var level = heading.Groups[1].Value.Length;
                sb.Append($"<h{level + 2}>").Append(Inline(heading.Groups[2].Value)).Append($"</h{level + 2}>");
                continue;
            }

            var ul = Regex.Match(line, @"^\s*[-*]\s+(.*)$");
            if (ul.Success)
            {
                ClosePara();
                if (inOl) { sb.Append("</ol>"); inOl = false; }
                if (!inUl) { sb.Append("<ul>"); inUl = true; }
                sb.Append("<li>").Append(Inline(ul.Groups[1].Value)).Append("</li>");
                continue;
            }

            var ol = Regex.Match(line, @"^\s*\d+\.\s+(.*)$");
            if (ol.Success)
            {
                ClosePara();
                if (inUl) { sb.Append("</ul>"); inUl = false; }
                if (!inOl) { sb.Append("<ol>"); inOl = true; }
                sb.Append("<li>").Append(Inline(ol.Groups[1].Value)).Append("</li>");
                continue;
            }

            var quote = Regex.Match(line, @"^>\s?(.*)$");
            if (quote.Success)
            {
                ClosePara(); CloseLists();
                sb.Append("<blockquote>").Append(Inline(quote.Groups[1].Value)).Append("</blockquote>");
                continue;
            }

            CloseLists();
            if (!inPara) { sb.Append("<p>"); inPara = true; }
            else { sb.Append("<br />"); }
            sb.Append(Inline(line));
        }

        ClosePara(); CloseLists();

        var htmlOut = sb.ToString();
        foreach (var kv in placeholders)
            htmlOut = htmlOut.Replace(WebUtility.HtmlEncode(kv.Key), kv.Value).Replace(kv.Key, kv.Value);

        return htmlOut;
    }

    private static string Inline(string input)
    {
        var s = WebUtility.HtmlEncode(input);

        // inline code
        s = Regex.Replace(s, @"`([^`]+)`", "<code>$1</code>");
        // bold
        s = Regex.Replace(s, @"\*\*([^*]+)\*\*", "<strong>$1</strong>");
        s = Regex.Replace(s, @"__([^_]+)__", "<strong>$1</strong>");
        // italic
        s = Regex.Replace(s, @"(?<!\*)\*([^*\n]+)\*(?!\*)", "<em>$1</em>");
        s = Regex.Replace(s, @"(?<!_)_([^_\n]+)_(?!_)", "<em>$1</em>");
        // links [text](url) - only http(s)
        s = Regex.Replace(s, @"\[([^\]]+)\]\((https?://[^\s)]+)\)", m =>
        {
            var label = m.Groups[1].Value;
            var url = m.Groups[2].Value;
            return $"<a href=\"{url}\" target=\"_blank\" rel=\"noopener noreferrer\">{label}</a>";
        });

        return s;
    }
}
