# Changelog

## v1.3.2

- Aligned `Glacier.Graph` (`1.3.0`) and `Glacier.Polaris` (`1.2.7`) package dependencies.

## v1.3.1

- Aligned package dependencies on `Glacier.Polaris` `1.2.6`, `Glacier.Graph` `1.2.1`, and `System.IO.Hashing`, hardened GDoc handle/pin disposal, and added table column bounds and cycle checks.

## v1.3.0 / `.gdoc` v2 Unification

- Unified `GDocWriter`/`GDocReader` and `Binary.GdocWriter`/`GdocReader` onto the `.gdoc` v2 format (`0x434F4447`, `Version = 2`, 48-byte AST nodes, `uint` text/span lengths, native `GdocMetadataEntry` table, hardware IEEE 802.3 CRC-32 via `System.IO.Hashing.Crc32`), while retaining legacy v1 read support.
- Added atomic `Interlocked` disposal guards, safe MMF cleanup on open failure, and relative-offset stream padding.
- Replaced recursive AST traversals with pooled iterative `ValueDocNodeStack<T>` loops across `DocNode.GetFullText`, `TreeSearch`, `TreeSerializer`, `GraphContextDecoupler`, and `GlacierStorageDocExtensions`.
- Added `Vector128` SIMD path, `CountPatches`, short-segment delimiter flushing, and keyword boundary checks to `SimdDocTreePatchChunker`.
