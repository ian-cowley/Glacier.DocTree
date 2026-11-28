# Glacier.DocTree User Manual

This manual covers all public APIs in `Glacier.DocTree`: Markdown parsing, iterative AST search and LLM context bundling, lazy JSON and binary `.gdoc` v2 storage, SIMD UTF-8 patch chunking, and columnar/graph context decoupling.

## Table of Contents

1. [Parsing Markdown into `DocNode` Trees](#1-parsing-markdown-into-docnode-trees)
2. [Iterative Search and LLM Context Bundles (`TreeSearch`)](#2-iterative-search-and-llm-context-bundles-treesearch)
3. [Lazy Directory Persistence (`TreeSerializer` & `LazyDocNode`)](#3-lazy-directory-persistence-treeserializer--lazydocnode)
4. [Binary `.gdoc` v2 Storage (`GdocWriter`, `GDocWriter`, & `GlacierStorageDocExtensions`)](#4-binary-gdoc-v2-storage-gdocwriter-gdocwriter--glacierstoragedocextensions)
5. [SIMD Byte-Patch Chunking (`SimdDocTreePatchChunker`)](#5-simd-byte-patch-chunking-simddoctreepatchchunker)
6. [Columnar & Graph Context Decoupling](#6-columnar--graph-context-decoupling)

---

## 1. Parsing Markdown into `DocNode` Trees

`SpanMarkdownParser` (`Glacier.DocTree.Parser`) and `MarkdownTreeParser` (`Glacier.DocTree.Core`) convert a `string` or `ReadOnlySpan<char>` into a tree of `DocNode` nodes using `NodeType` variants:
- Headings: `Root`, `Header1`..`Header6`
- Content blocks: `Paragraph`, `CodeBlock`, `List`

```csharp
using Glacier.DocTree.Core;
using Glacier.DocTree.Parser;

var parser = new MarkdownTreeParser();
DocNode root = parser.Parse(markdownString);

// Zero-string wrapper overload directly via SpanMarkdownParser:
DocNode spanRoot = SpanMarkdownParser.Parse(markdownString.AsSpan());
string allText = spanRoot.GetFullText();
```

Each `DocNode` exposes `Type`, `Content`, `Metadata` (`Dictionary<string, string>`), `Parent`, `Children`, `AddChild`, and iterative `GetFullText()`.

---

## 2. Iterative Search and LLM Context Bundles (`TreeSearch`)

`TreeSearch` inspects `DocNode` hierarchies iteratively using pooled scratch stacks (no call-stack recursion):

```csharp
using Glacier.DocTree.Traversal;

var search = new TreeSearch(root);

// Find first matching Header1..Header6 (case-insensitive by default)
DocNode? rateLimits = search.FindHeader("Rate Limits");

// Collect Paragraph, List, and CodeBlock nodes containing a keyword
List<DocNode> matches = search.FindContainingText("Bearer");

// Build cycle-checked heading breadcrumb path
if (rateLimits != null)
{
    string breadcrumb = TreeSearch.GetSemanticPath(rateLimits);
    // e.g. "Document Root > Service Manual > Usage Policies > Rate Limits"
}

// Package breadcrumb + full descendant subtree into a single prompt block
string llmBundle = search.GetLlmContextBundle("Rate Limits");
```

---

## 3. Lazy Directory Persistence (`TreeSerializer` & `LazyDocNode`)

Split large document trees into per-node JSON files (`root.json` plus child UUID JSON files) so cold sections remain unread on disk until accessed:

```csharp
using Glacier.DocTree.Core;

// Writes child files first, atomically swaps root.json, and prunes only stale previous tree files
TreeSerializer.Serialize(root, "./doc_cache");

// Returns a LazyDocNode proxy for "root"; children deserialize on first property access
DocNode lazyRoot = TreeSerializer.DeserializeLazy("./doc_cache");
```

`LazyDocNode` validates node identifiers to reject path traversal characters (`/`, `\`, `:`, `..`).

---

## 4. Binary `.gdoc` v2 Storage (`GdocWriter`, `GDocWriter`, & `GlacierStorageDocExtensions`)

`Glacier.DocTree` provides two high-level ways to read and write single-file memory-mappable `.gdoc` v2 archives (`Magic = "GDOC"`, hardware IEEE 802.3 CRC-32 payload integrity, backward-compatible with legacy v1 archives):

### Extension Methods & `TreeSerializer` Binary Helpers

```csharp
using Glacier.DocTree.Binary;
using Glacier.DocTree.Core;

// Save directly from any DocNode
root.SaveGdoc("guide.gdoc");
byte[] bytes = root.ToGdocBytes();
DocNode loaded = GlacierStorageDocExtensions.LoadGdoc(bytes);

// Or via TreeSerializer
TreeSerializer.SerializeBinary(root, "guide.gdoc");
DocNode copy = TreeSerializer.DeserializeBinary("guide.gdoc");

// Zero-copy read-only MMF inspection
using GdocReader reader = TreeSerializer.OpenBinary("guide.gdoc");
Console.WriteLine($"Nodes: {reader.NodeCount}, Metadata entries: {reader.MetadataCount}");
```

`GlacierStorageDocExtensions.SaveGdoc` also accepts any writable `Stream`, and preserves exact `NodeType` values (including `Header4`–`Header6`) alongside per-node `Metadata`.

### Low-Level Unified AST + Embedding Archive (`Glacier.DocTree.GDoc`)

Use `GDocWriter` and `GDocReader` directly when storing dense float embeddings or byte-offset `GDocTokenSpan` records alongside AST nodes:

```csharp
using Glacier.DocTree.GDoc;

var writer = new GDocWriter(vectorDim: 768);
uint docId = writer.AddNode(GDocNodeType.Document, "Root");
uint spanIdx = writer.AddTokenSpan(startOffset: 0, endOffset: 12, tokenType: 1);
uint vecIdx = writer.AddVector(embedding768);
uint h1Id = writer.AddNode(GDocNodeType.Heading1, "Overview", parentId: docId, tokenSpanIndex: spanIdx, vectorIndex: vecIdx);
writer.LinkChild(docId, h1Id);
writer.WriteToFile("indexed.gdoc");

using GDocReader mmfReader = GDocReader.OpenFile("indexed.gdoc");
Console.WriteLine($"AST Nodes: {mmfReader.NodeCount}, Vectors: {mmfReader.VectorCount} x {mmfReader.VectorDim}");
```

---

## 5. SIMD Byte-Patch Chunking (`SimdDocTreePatchChunker`)

`SimdDocTreePatchChunker` (`Glacier.DocTree.Lexer`) scans raw UTF-8 `ReadOnlySpan<byte>` buffers for structural boundaries (`ScopeOpen`, `ScopeClose`, `Declaration`, `Statement`, `KeyValuePair`, `DocHeader`, `IndentationCluster`, `VerbatimText`) with zero heap allocations:

```csharp
using System.Text;
using Glacier.DocTree.Lexer;

ReadOnlySpan<byte> utf8Source = Encoding.UTF8.GetBytes(sourceCode);
int patchCount = SimdDocTreePatchChunker.CountPatches(utf8Source);

Span<StructuralPatch> patches = new StructuralPatch[patchCount];
int written = SimdDocTreePatchChunker.ChunkUtf8(utf8Source, patches);
```

Each 16-byte `StructuralPatch` records `Type`, `Flags`, `ByteOffset`, `ByteLength`, `TokenEquivEstimate`, and an FNV-1a content `HashCode`.

---

## 6. Columnar & Graph Context Decoupling

Offload large tables and relationship graphs out of raw prompt text into native Glacier stores (`Glacier.DocTree.Context`):

### Tabular Markdown -> `Glacier.Polaris.DataFrame`

```csharp
using Glacier.DocTree.Context;
using Glacier.Polaris;

DataFrame tableDf = ColumnarContextDecoupler.DecoupleMarkdownTable(markdownTableText);
string promptRef = ColumnarContextDecoupler.CreateContextReference("Metrics", (int)tableDf.RowCount, tableDf.ColumnCount);
// "[POLARIS_REF: Table=Metrics, Rows=..., Cols=...]"
```

Numeric columns infer `Int32Series` or `Float32Series` automatically while mixed/textual columns materialize as string series.

### Document Hierarchy & Links -> `Glacier.Graph.Storage.GraphStore`

```csharp
using Glacier.DocTree.Context;
using Glacier.Graph.Storage;

GraphStore graph = GraphContextDecoupler.ExtractDocumentGraph(root);
string graphRef = GraphContextDecoupler.CreateContextReference("Docs", graph.NodeCount, graph.EdgeCount);
```

Extracts hierarchical `CONTAINS` edges between parent and child sections alongside `LINKS_TO` cross-references parsed from Markdown and wiki-style links.

### Credits

Developed by Ian Cowley, Antigravity (Google DeepMind) and Claude.
