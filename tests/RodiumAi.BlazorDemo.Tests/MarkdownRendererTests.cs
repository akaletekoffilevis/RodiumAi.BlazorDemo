using RodiumAi.BlazorDemo.Services;
using Xunit;

namespace RodiumAi.BlazorDemo.Tests;

public sealed class MarkdownRendererTests
{
    [Fact]
    public void EscapesRawHtml()
    {
        var html = MarkdownRenderer.ToSafeHtml("<script>alert(1)</script>\n\n<img src=x onerror=alert(1)>");

        Assert.DoesNotContain("<script>", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("&lt;script&gt;", html);
    }

    [Fact]
    public void WrapsFencedCodeBlocksWithCopyButton()
    {
        var html = MarkdownRenderer.ToSafeHtml("```csharp\nvar x = 1;\n```");

        Assert.Contains("class=\"code-block\"", html);
        Assert.Contains("class=\"code-copy-btn\"", html);
        Assert.Contains("<span>csharp</span>", html);
        Assert.Contains("var x = 1;", html);
    }

    [Fact]
    public void RendersCommonMarkup()
    {
        var html = MarkdownRenderer.ToSafeHtml("# Title\n\n- one\n- two\n\n`inline`");

        Assert.Contains(">Title</h1>", html);
        Assert.Contains("<li>one</li>", html);
        Assert.Contains("<code>inline</code>", html);
    }

    [Fact]
    public void AllowsSafeLinksAndDropsUnsafeSchemes()
    {
        var html = MarkdownRenderer.ToSafeHtml("[Docs](https://example.com) [Bad](javascript:alert(1))");

        Assert.Contains("href=\"https://example.com\"", html);
        Assert.Contains("target=\"_blank\"", html);
        Assert.Contains("rel=\"noopener noreferrer\"", html);
        Assert.DoesNotContain("javascript:", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ReturnsEmptyForBlankInput()
    {
        Assert.Equal("", MarkdownRenderer.ToSafeHtml(null));
        Assert.Equal("", MarkdownRenderer.ToSafeHtml("   \n  "));
    }
}
