# Glacier.DocTree Benchmarks

All measurements below come from direct `Release` executions on this workstation (no extrapolated or simulated numbers).

## Hardware & Runtime Environment

- **CPU:** AMD Ryzen AI 9 HX 370 w/ Radeon 890M (12 physical cores, 24 logical threads, AVX-512)
- **Memory & OS:** 31 GB RAM, Windows 11 (`10.0.26300.0`)
- **Runtime:** `.NET 10.0.16` (`.NET SDK 11.0.101`, `Release`, `TieredPGO=true`, `ServerGarbageCollection=true`)

## Measured Parser, `.gdoc` v2, and SIMD Chunker Latency

Measured across `30–50` iterations after `5–10` warmup runs on a 200-section Markdown document (`33,582 B` UTF-8 with headings, bullet lists, and fenced C# code blocks):

| Operation | Scope | Mean Latency | Mean Allocated | Notes |
| :--- | :--- | ---: | ---: | :--- |
| `MarkdownTreeParser.Parse` | `33,582 B` (200 sections) | `0.089 ms` | `351,737 B` | Iterative level-stack AST build |
| `TreeSearch.GetLlmContextBundle` | `"Subsection 150.1"` | `0.1001 ms` | `2,473 B` | Breadcrumb + subtree text bundle |
| `ToGdocBytes` (`.gdoc` v2) | Full AST (`79,152 B` binary) | `0.416 ms` | `341,609 B` | Includes hardware IEEE 802.3 CRC-32 |
| `GlacierStorageDocExtensions.LoadGdoc` | `79,152 B` `.gdoc` v2 | `0.656 ms` | `474,252 B` | Verifies CRC-32 and rebuilds AST |
| `SimdDocTreePatchChunker.ChunkUtf8` | `33,582 B` UTF-8 -> `1,002` patches | `0.0114 ms` | **`0 B`** | `Vector512`/`Vector256`/`Vector128` scan |

In the ecosystem storage suite (`Glacier.Storage.Benchmarks --run-direct` on `.NET 10.0.15`), `.gdoc` memory-mapped 768-D SIMD cosine search (`200` queries x `1,000` nodes) measured `72 ms` (`2,767 queries/s`).

## Reproduce Locally

Run the sample demo and test suite in `Release`:

```bash
dotnet run --project samples/Glacier.DocTree.Demo/Glacier.DocTree.Demo.csproj -c Release
dotnet test Glacier.DocTree.slnx -c Release
```
