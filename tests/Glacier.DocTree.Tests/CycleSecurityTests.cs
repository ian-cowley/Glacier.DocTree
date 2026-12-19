using Glacier.DocTree.Binary;
using Glacier.DocTree.Context;
using Glacier.DocTree.Core;
using Glacier.DocTree.Traversal;
using Xunit;

namespace Glacier.DocTree.Tests;

public sealed class CycleSecurityTests
{
    private static DocNode CreateTwoNodeCycle()
    {
        var root = new DocNode { Type = NodeType.Root, Content = "Root" };
        var a = new DocNode { Type = NodeType.Header1, Content = "Section A" };
        var b = new DocNode { Type = NodeType.Paragraph, Content = "Paragraph B" };
        root.AddChild(a);
        a.AddChild(b);
        b.Children.Add(a); // force cycle bypassing AddChild
        return root;
    }

    [Fact]
    public void TreeSerializer_Serialize_ThrowsOnCyclicDocNode()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"glacier_doctree_cyc_{Guid.NewGuid():N}");
        try
        {
            Assert.Throws<InvalidOperationException>(() => TreeSerializer.Serialize(CreateTwoNodeCycle(), tempDir));
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void GlacierStorageDocExtensions_ToGdocBytes_ThrowsOnCyclicDocNode()
    {
        Assert.Throws<InvalidOperationException>(() => CreateTwoNodeCycle().ToGdocBytes());
    }

    [Fact]
    public void GraphContextDecoupler_ThrowsOnCyclicDocNode()
    {
        Assert.Throws<InvalidOperationException>(() => GraphContextDecoupler.ExtractDocumentGraph(CreateTwoNodeCycle()));
    }

    [Fact]
    public void TreeSearch_FindHeaderAndFindContainingText_ThrowOnCyclicDocNode()
    {
        var search = new TreeSearch(CreateTwoNodeCycle());
        Assert.Throws<InvalidOperationException>(() => search.FindHeader("Missing"));
        Assert.Throws<InvalidOperationException>(() => search.FindContainingText("Missing"));
    }

    [Fact]
    public void GdocReader_ToDocNodeTree_RoundTripsValidTree()
    {
        var root = new DocNode { Type = NodeType.Root, Content = "Root" };
        var a = new DocNode { Type = NodeType.Header1, Content = "A" };
        var b = new DocNode { Type = NodeType.Paragraph, Content = "B" };
        root.AddChild(a);
        a.AddChild(b);

        string tempFile = Path.Combine(Path.GetTempPath(), $"glacier_doctree_rt_{Guid.NewGuid():N}.gdoc");
        try
        {
            byte[] gdoc = root.ToGdocBytes();
            File.WriteAllBytes(tempFile, gdoc);
            using var reader = new GdocReader(tempFile);
            DocNode tree = reader.ToDocNodeTree();
            Assert.Single(tree.Children);
            Assert.Single(tree.Children[0].Children);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }
}
