# Glacier.DocTree Architecture

![Glacier.DocTree Architecture](../assets/architecture.jpg)

`Glacier.DocTree` separates structural document parsing, out-of-core binary storage, SIMD UTF-8 boundary scanning, and external columnar/graph offloading while keeping traversals strictly iterative so deep Markdown hierarchies never overflow the call stack.

## Subsystem Topology

```
  Markdown (ReadOnlySpan<char>) ──► SpanLineEnumerator + levels[0..6]
                                           │
                                           ▼
                                  DocNode AST Hierarchy
                 ┌─────────────────────────┼─────────────────────────┐
                 ▼                         ▼                         ▼
         TreeSearch (Iterative)     TreeSerializer           Context Decouplers
     ValueDocNodeStack<DocNode>  ┌─────────┴─────────┐     ┌─────────┴──────────┐
                                 ▼                   ▼     ▼                    ▼
                          Lazy JSON Dir       Unified .gdoc v2         Polaris DataFrame
                          (LazyDocNode)      ("GDOC" MMF + CRC32)      & GraphStore (CSR)
```

## 1. Span-Tokenized Markdown Parser (`SpanMarkdownParser`)

- Scans lines sequentially via the allocation-free `SpanLineEnumerator` `ref struct`.
- Maintains an active header stack `levels[0..6]` (`Root` through `Header6`): opening an `H(k)` attaches it to the deepest active parent `< k` and clears levels `> k`, preserving semantic ownership even when documents skip heading levels.
- Tracks fenced code blocks (` ``` `), ordered/unordered lists, and paragraphs as children of the deepest open heading.

## 2. Iterative AST Traversal (`ValueDocNodeStack<T>`)

Deep or pathologically nested documents are walked using `ValueDocNodeStack<T>` (stack/pooled struct stack) instead of call-stack recursion in:
- `DocNode.GetFullText()` (including cycle guarding after `1024` popped nodes via reference equality tracking)
- `TreeSearch.FindHeader` and `FindContainingText` (`TreeSearch.GetSemanticPath` also detects parent cycles using Floyd's tortoise-and-hare pointer check)
- `TreeSerializer.Serialize`, `GlacierStorageDocExtensions.BuildGDocWriter`, and `GraphContextDecoupler`

## 3. Unified `.gdoc` v2 Binary Format & Lazy JSON Persistence

- **Unified Header (`GDocHeader`, 64 bytes explicit layout)**:
  - `Magic = 0x434F4447` (`"GDOC"` little-endian), `Version = 2` (legacy v1 magic `0x47444F43` and 32-byte `GDocAstNodeV1` remain readable in `GdocReader` / `GDocReader`).
  - Records offsets and sizes for the UTF-8 String Pool, AST Node Table (`GDocAstNode`, 48 bytes each with `uint` text/token-span lengths and native `MetadataIndex`/`MetadataCount`), `GDocTokenSpan` table (16 bytes), float vector embedding table, `GdocMetadataEntry` table, and hardware-accelerated IEEE 802.3 `PayloadCrc32` computed via `System.IO.Hashing.Crc32`.
- **Memory-Mapped Access & Disposal**: `GdocReader` and `GDocReader` map files read-only via `MemoryMappedFile` + `AcquirePointer`, guard accessors against disposal with `Interlocked` atomic state transitions, and clean up partially acquired handles if validation fails.
- **Lazy Directory Persistence (`TreeSerializer` + `LazyDocNode`)**: Writes one JSON file per node using Native AOT `DocTreeJsonContext`, atomically swaps `root.json` via temporary file + `File.Move`, and prunes only stale child JSON files belonging to the previous serialized tree while leaving unrelated `*.json` files untouched.

## 4. SIMD Structural Chunking (`SimdDocTreePatchChunker`)

- Scans raw UTF-8 `ReadOnlySpan<byte>` buffers across `Vector512<byte>` (64B/step), `Vector256<byte>` (32B/step), `Vector128<byte>` (16B/step), and scalar tail paths to locate structural delimiters (`\n`, `;`, `{`, `}`, `(`, `)`, `#`, space/tab clusters, and keyword word boundaries).
- Emits 16-byte `StructuralPatch` descriptors (`PatchType`, flags, `ByteOffset`, `ByteLength`, `TokenEquivEstimate`, FNV-1a `HashCode`) with strict zero heap allocations for both `ChunkUtf8` and `CountPatches`.

## 5. Context Decoupling (`ColumnarContextDecoupler` & `GraphContextDecoupler`)

- **`ColumnarContextDecoupler`**: Converts Markdown pipe tables directly into strongly typed `Glacier.Polaris` series (`Int32Series`, `Float32Series`, or string series) inside an Arrow-aligned `DataFrame` and emits lightweight prompt reference tags (`[POLARIS_REF: ...]`).
- **`GraphContextDecoupler`**: Builds deterministic node IDs from structural tree path hashes and emits `CONTAINS` hierarchy edges plus extracted Markdown/wiki `LINKS_TO` cross-references into `Glacier.Graph.Storage.GraphStore`.

### Credits

Developed by Ian Cowley, Antigravity (Google DeepMind) and Claude.
