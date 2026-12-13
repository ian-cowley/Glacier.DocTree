# Tutorial 01: Getting Started with Glacier.DocTree

This tutorial shows how to parse a Markdown document into an AST with `Glacier.DocTree`, extract a breadcrumb-aware LLM context bundle, and save the tree to `.gdoc` v2 binary format.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## Step 1: Create a Project and Install Glacier.DocTree

```bash
dotnet new console -n DocTreeQuickstart
cd DocTreeQuickstart
dotnet add package Glacier.DocTree
```

If developing against a local repository clone:

```bash
dotnet add reference ../Glacier.DocTree/src/Glacier.DocTree/Glacier.DocTree.csproj
```

## Step 2: Parse Markdown and Extract a Section Bundle

`MarkdownTreeParser` builds a hierarchy of `DocNode` headings, paragraphs, lists, and code blocks, and `TreeSearch` formats any matching section with its heading path:

```csharp
using Glacier.DocTree.Core;
using Glacier.DocTree.Traversal;

string docText = """
# Deployment Guide

## Environment Setup
Install .NET 10 SDK on your build runner.

### Secrets Handling
Load keys from environment variables or dotnet user-secrets.
""";

var parser = new MarkdownTreeParser();
DocNode root = parser.Parse(docText);

var search = new TreeSearch(root);
string bundle = search.GetLlmContextBundle("Secrets Handling");
Console.WriteLine(bundle);
```

## Step 3: Save and Reload Binary `.gdoc` v2

Persist the tree to a single memory-mappable `.gdoc` archive with hardware CRC-32 validation, or slice raw UTF-8 buffers with `SimdDocTreePatchChunker`:

```csharp
using System.Text;
using Glacier.DocTree.Binary;
using Glacier.DocTree.Lexer;

root.SaveGdoc("guide.gdoc");
DocNode reloaded = TreeSerializer.DeserializeBinary("guide.gdoc");
Console.WriteLine($"Reloaded root children: {reloaded.Children.Count}");

byte[] utf8 = Encoding.UTF8.GetBytes(docText);
Span<StructuralPatch> patches = new StructuralPatch[32];
int patchCount = SimdDocTreePatchChunker.ChunkUtf8(utf8, patches);
Console.WriteLine($"Detected {patchCount} structural patches.");
```

Run `dotnet run -c Release`, or try the bundled demo (`dotnet run --project samples/Glacier.DocTree.Demo/Glacier.DocTree.Demo.csproj -c Release`).

## Next Steps

- Read the [User Manual](../manual.md) for lazy per-node JSON persistence (`LazyDocNode`) and `ColumnarContextDecoupler` / `GraphContextDecoupler`.
- Check [Architecture](../architecture.md) for the 64-byte `.gdoc` v2 header specification and iterative traversal invariants.
