using System.Net;
using System.Text.RegularExpressions;
using Markdig;

namespace RodiumAi.BlazorDemo.Services;

public static class MarkdownRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .DisableHtml()
        .Build();

    public static string ToSafeHtml(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown)) return "";

        var html = Markdown.ToHtml(markdown, Pipeline);

        // Wrap fenced code blocks with a header + copy affordance.
        html = Regex.Replace(html, @"<pre><code([^>]*)>([\s\S]*?)</code></pre>", m =>
        {
            var attrs = m.Groups[1].Value;
            var langMatch = Regex.Match(attrs, @"language-([a-zA-Z0-9_+#.-]+)");
            var lang = langMatch.Success ? langMatch.Groups[1].Value : "code";
            return "<div class=\"code-block\"><div class=\"code-block-header\"><span>" +
                   WebUtility.HtmlEncode(lang) +
                   "</span><button type=\"button\" class=\"code-copy-btn\">Copy</button></div>" +
                   "<pre><code" + attrs + ">" + m.Groups[2].Value + "</code></pre></div>";
        }, RegexOptions.IgnoreCase);

        // Keep only safe external links and open them in a new tab.
        html = Regex.Replace(html, @"<a\b[^>]*href=""([^""]*)""[^>]*>([\s\S]*?)</a>", m =>
        {
            var href = WebUtility.HtmlDecode(m.Groups[1].Value);
            var isSafe = Uri.TryCreate(href, UriKind.Absolute, out var uri) &&
                         (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeMailto);
            if (!isSafe) return "<span>" + m.Groups[2].Value + "</span>";
            var safeHref = WebUtility.HtmlEncode(href).Replace("\"", "&quot;");
            return $"<a href=\"{safeHref}\" target=\"_blank\" rel=\"noopener noreferrer\">{m.Groups[2].Value}</a>";
        }, RegexOptions.IgnoreCase);

        return html;
    }
}
