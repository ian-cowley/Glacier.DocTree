![Glacier.DocTree Banner](assets/banner.jpg)

# Glacier.DocTree

[![License: MIT](https://img.shields.io/badge/License-MIT-0891b2.svg)](LICENSE)
[![.NET 10+](https://img.shields.io/badge/.NET-10%2B-512bd4.svg)](https://dotnet.microsoft.com/)
[![Native AOT](https://img.shields.io/badge/Native%20AOT-Ready-brightgreen.svg)](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)
[![NuGet Version](https://img.shields.io/nuget/v/Glacier.DocTree.svg)](https://www.nuget.org/packages/Glacier.DocTree/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Glacier.DocTree.svg)](https://www.nuget.org/packages/Glacier.DocTree/)
[![Website](https://img.shields.io/badge/Website-glaciersoftware.dev-06b6d4.svg)](https://glaciersoftware.dev/)
[![Glacier Ecosystem](https://img.shields.io/badge/Glacier-Ecosystem-0891b2.svg)](https://github.com/ian-cowley/Glacier.Ecosystem)

`Glacier.DocTree` turns Markdown files and code-mixed documents into a navigable tree of headings, paragraphs, lists, and code blocks for .NET 10+. Instead of slicing text blindly across fixed token windows, your RAG pipeline or local documentation tool can pull whole breadcrumb-prefixed sections (`TreeSearch`) with parent context intact.

Every parser and traversal avoids call-stack recursion using pooled `ValueDocNodeStack<T>` structures. Trees serialize lazily as per-node JSON directories or memory-mapped CRC-32-verified `.gdoc` v2 binaries, while `SimdDocTreePatchChunker` slices UTF-8 buffers across AVX-512/AVX2/`Vector128` lanes with zero heap allocation and decouplers export tables and links directly into `Glacier.Polaris` and `Glacier.Graph`.

![Glacier.DocTree Architecture](assets/architecture.jpg)

## Quick Start

Install from NuGet:

```bash
dotnet add package Glacier.DocTree
```

Parse Markdown into an AST, query a section with its heading breadcrumb, and save to `.gdoc` v2 binary:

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

root.SaveGdoc("manual.gdoc");
DocNode reloaded = TreeSerializer.DeserializeBinary("manual.gdoc");
```

## Key Capabilities

| Area | What It Provides | Mechanics |
| :--- | :--- | :--- |
| **Markdown AST** | Nested `DocNode` elements (`Root`, `Header1`–`Header6`, `Paragraph`, `CodeBlock`, `List`) | Allocation-free `SpanLineEnumerator` (`SpanMarkdownParser` / `MarkdownTreeParser`) |
| **Iterative Search & Prompts** | `FindHeader`, `FindContainingText`, `GetSemanticPath`, `GetLlmContextBundle` | `ValueDocNodeStack<T>` + Floyd cycle detection |
| **Lazy JSON & `.gdoc` v2** | Per-node JSON directories (`LazyDocNode`) or single-file `.gdoc` v2 binary archives | Memory-mapped `GdocReader`/`GDocReader`, CRC-32 checksums, Native AOT JSON |
| **SIMD Patch Chunking** | 16-byte `StructuralPatch` descriptors over UTF-8 code, Markdown, or JSON | AVX-512 / AVX2 / `Vector128` with `0 B` heap allocation on `ChunkUtf8` |
| **Context Decoupling** | Markdown tables -> `Glacier.Polaris` `DataFrame`; hierarchy & links -> `Glacier.Graph` | `ColumnarContextDecoupler` and `GraphContextDecoupler` |

## Benchmarks

Measured in `Release` on Windows 11 (`.NET 10.0.16`, AMD Ryzen AI 9 HX 370) on a 200-section Markdown tree (`33,582 B`):

| Operation | Scope | Mean Latency | Mean Allocated |
| :--- | :--- | ---: | ---: |
| `MarkdownTreeParser.Parse` | `33,582 B` Markdown tree | `0.089 ms` | `351,737 B` |
| `ToGdocBytes` / `LoadGdoc` (`.gdoc` v2) | `79,152 B` CRC-32 archive | `0.416 ms` / `0.656 ms` | `341 KB` / `474 KB` |
| `SimdDocTreePatchChunker.ChunkUtf8` | `33,582 B` -> `1,002` patches | `0.0114 ms` | **`0 B`** |

See [Benchmarks](docs/benchmarks.md) for full details and `.gdoc` SIMD cosine search timings.

## Go Deeper

- [Tutorial 01: Getting Started](docs/tutorials/01_getting_started.md) — parse Markdown trees, extract prompt bundles, and chunk UTF-8 with SIMD
- [User Manual](docs/manual.md) — `TreeSearch`, lazy JSON vs. `.gdoc` v2 persistence, SIMD patch chunking, and decouplers
- [Architecture](docs/architecture.md) — level stack, iterative traversal, 64-byte `.gdoc` v2 header layout, and SIMD chunker
- [Benchmarks](docs/benchmarks.md), [Changelog](CHANGELOG.md), and [Demo App](samples/Glacier.DocTree.Demo/Glacier.DocTree.Demo.csproj) — Release timings, release history, and runnable sample
- [Design Background (DEV.to)](https://dev.to/iancowley/why-naive-rag-is-dead-i-built-a-zero-dependency-c-semantic-tree-parser-2ph8) — original architectural write-up from v1.0

## Part of the Glacier Ecosystem

`Glacier.DocTree` feeds structural document chunks, tables, and entity links straight into the [Glacier Ecosystem](https://github.com/ian-cowley/Glacier.Ecosystem):

- [Glacier.Rag](https://github.com/ian-cowley/Glacier.Rag) — in-process GraphRAG combining dense vectors with entity graphs
- [Glacier.Graph](https://github.com/ian-cowley/Glacier.Graph) — zero-allocation Forward Star CSR graph store receiving `CONTAINS` and `LINKS_TO` edges
- [Glacier.Polaris](https://github.com/ian-cowley/Glacier.Polaris) — columnar DataFrame receiving decoupled Markdown tables
- [Glacier.Pdf](https://github.com/ian-cowley/Glacier.Pdf) — extracts and sanitizes PDF and HTML text prior to downstream tree chunking
- [Glacier.Bundle](https://github.com/ian-cowley/Glacier.Bundle) — token-budgeted prompt compiler over `DocTree`, `Vector`, `Graph`, and `Polaris`

## Credits & Support

Created by **Ian Cowley** — **[Glacier Software](https://glaciersoftware.dev/)** · MIT License ([LICENSE](LICENSE))  
Developed with Antigravity (Google DeepMind) and Claude.

- **Website & Docs:** [glaciersoftware.dev](https://glaciersoftware.dev/)
- **All Repositories:** [github.com/ian-cowley](https://github.com/ian-cowley)
- **GitHub Sponsors:** [github.com/sponsors/ian-cowley](https://github.com/sponsors/ian-cowley)
- **Buy Me a Coffee:** [buymeacoffee.com/glaciersoftware](https://buymeacoffee.com/glaciersoftware)
