namespace Glacier.DocTree.Tests;

using System;
using System.Diagnostics;
using System.Text;
using Glacier.DocTree.Parser;
using Xunit;

/// <summary>
/// Deterministic regression suite committing the SpanMarkdownParser adversarial fuzz payloads
/// from the Phase 1 parser audit.
/// </summary>
public sealed class FuzzCorpusRegressionTests
{
    [Fact]
    public void Markdown_Depth10000NestedBlockquotes_CompletesWithoutStackOverflow()
    {
        string md = new string('>', 10000) + " leaf";

        var sw = Stopwatch.StartNew();
        var node = SpanMarkdownParser.Parse(md.AsSpan());
        sw.Stop();

        Assert.NotNull(node);
        Assert.True(sw.ElapsedMilliseconds < 4000, $"Blockquote parse took {sw.ElapsedMilliseconds} ms (limit 4000 ms).");
    }

    [Fact]
    public void Markdown_10000IndentedNestedListItems_CompletesWithoutStackOverflow()
    {
        const int count = 10000;
        var sb = new StringBuilder(count * 72);
        for (int i = 0; i < count; i++)
        {
            sb.Append(' ', (i % 64) * 2).Append("- item\n");
        }

        var sw = Stopwatch.StartNew();
        var node = SpanMarkdownParser.Parse(sb.ToString().AsSpan());
        sw.Stop();

        Assert.NotNull(node);
        Assert.True(sw.ElapsedMilliseconds < 4000, $"Nested list parse took {sw.ElapsedMilliseconds} ms (limit 4000 ms).");
    }
}
