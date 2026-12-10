![Glacier.DocTree Banner](assets/banner.jpg)

# Glacier.DocTree

[![License: MIT](https://img.shields.io/badge/License-MIT-0891b2.svg)](LICENSE)
[![.NET 10+](https://img.shields.io/badge/.NET-10%2B-512bd4.svg)](https://dotnet.microsoft.com/)
[![Native AOT](https://img.shields.io/badge/Native%20AOT-Compatible-brightgreen.svg)](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)
[![NuGet Version](https://img.shields.io/nuget/v/Glacier.DocTree.svg)](https://www.nuget.org/packages/Glacier.DocTree/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Glacier.DocTree.svg)](https://www.nuget.org/packages/Glacier.DocTree/)
[![Website](https://img.shields.io/badge/Website-glaciersoftware.dev-06b6d4.svg)](https://glaciersoftware.dev/)

`Glacier.DocTree` is a hierarchical Markdown parser, structural chunker, and binary document AST library for .NET 10+. It turns Markdown files and code-mixed documents into a navigable tree of headings, paragraphs, lists, and code blocks instead of breaking text mid-section with fixed sliding windows.

For retrieval-augmented generation (RAG) and local document tooling, your application can extract breadcrumb-prefixed section bundles (`TreeSearch`), persist trees lazily per node or as memory-mapped `.gdoc` v2 binary archives, slice UTF-8 byte streams with SIMD boundary detection, and offload tables or link graphs into columnar and graph stores.

## Install

```bash
dotnet add package Glacier.DocTree
```

Packages referenced by `Glacier.DocTree`: `Glacier.Polaris`, `Glacier.Graph`, and `System.IO.Hashing`.

## Quick Start

Parse a Markdown document into an AST, query a heading section with breadcrumb context, and serialize to `.gdoc` v2 binary:

```csharp
using Glacier.DocTree.Binary;
using Glacier.DocTree.Core;
using Glacier.DocTree.Traversal;

string markdown = """
# Service Manual

## Authentication
All requests require a signed Bearer token.

### Rate Limits
Free tier is capped at 100 requests per minute.
""";

var parser = new MarkdownTreeParser();
DocNode root = parser.Parse(markdown);

var search = new TreeSearch(root);
string contextBundle = search.GetLlmContextBundle("Rate Limits");
// Includes: LOCATION: Document Root > Service Manual > Authentication > Rate Limits

// Persist to memory-mappable .gdoc v2 format and reload
root.SaveGdoc("manual.gdoc");
DocNode reloaded = TreeSerializer.DeserializeBinary("manual.gdoc");
```

## What You Can Do

- **Hierarchical Markdown AST (`SpanMarkdownParser` / `MarkdownTreeParser`)**: Parses Markdown (`ReadOnlySpan<char>` or `string`) into nested `DocNode` elements (`Root`, `Header1`–`Header6`, `Paragraph`, `CodeBlock`, `List`) while keeping parent-child ownership intact.
- **Iterative Search & LLM Bundles (`TreeSearch`)**: Find headings (`FindHeader`), filter content nodes (`FindContainingText`), build cycle-checked section breadcrumbs (`GetSemanticPath`), and format ready-to-prompt text blocks (`GetLlmContextBundle`).
- **Lazy JSON & Binary `.gdoc` v2 Storage**: Persist directories of per-node JSON files (`TreeSerializer.Serialize` + `DeserializeLazy` via `LazyDocNode`), or serialize single-file CRC-32-verified `.gdoc` v2 binaries (`TreeSerializer`, `Binary.GdocWriter`/`GdocReader`, `GDocWriter`/`GDocReader`, and `GlacierStorageDocExtensions`).
- **SIMD Byte-Patch Boundary Chunking (`SimdDocTreePatchChunker`)**: Split raw UTF-8 code, Markdown, or JSON buffers into 16-byte `StructuralPatch` descriptors (`ScopeOpen`, `ScopeClose`, `Declaration`, `Statement`, `KeyValuePair`, `DocHeader`, `IndentationCluster`, `VerbatimText`) with zero heap allocation on `ChunkUtf8` and `CountPatches`.
- **Columnar & Graph Context Decoupling**: Turn Markdown tables into Apache Arrow-aligned `Glacier.Polaris.DataFrame` instances (`ColumnarContextDecoupler`) and extract document hierarchy (`CONTAINS`) and cross-link (`LINKS_TO`) edges into `Glacier.Graph` CSR stores (`GraphContextDecoupler`).

## Platform & Compatibility

- **Runtime**: .NET 10.0 (`net10.0`), `<IsAotCompatible>true</IsAotCompatible>`, source-generated JSON context (`DocTreeJsonContext`) with no runtime reflection.
- **SIMD Intrinsics**: `SimdDocTreePatchChunker` accelerates scanning on AVX-512, AVX2 (`Vector256`), and `Vector128` hardware with automatic scalar fallback.

## Documentation

- [User Manual](docs/manual.md) — Parsing, `TreeSearch`, lazy JSON and binary `.gdoc` storage, SIMD patch chunking, and context decouplers
- [Architecture](docs/architecture.md) — Parser level stack, iterative traversal, `.gdoc` v2 binary layout, and SIMD chunker design
- [Changelog](CHANGELOG.md) — Version history and format notes
- [Design Background (DEV.to)](https://dev.to/iancowley/why-naive-rag-is-dead-i-built-a-zero-dependency-c-semantic-tree-parser-2ph8) — Original architectural write-up from v1.0

## License & Credits

Licensed under the [MIT License](LICENSE). Copyright (c) 2026 Ian Cowley.

Developed by Ian Cowley, Antigravity (Google DeepMind) and Claude.
