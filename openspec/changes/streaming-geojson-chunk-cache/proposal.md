# Proposal

## Why

When preparing spatial chunks from large OpenStreetMap GeoJSON files (e.g. 3 GB), the current pipeline deserializes the entire `FeatureCollection` into managed objects, builds the full in-memory `Grafo` with a global string-keyed vertex dictionary, and duplicates all vertices and edges into chunk dictionaries before serializing JSON strings. This causes tens of gigabytes of RAM consumption and prevents chunk preparation from completing.

## What Changes

- Introduce a bounded-memory streaming GeoJSON ingestion pipeline that parses features one at a time via `Utf8JsonReader` in two passes (bounding-box scan, then spatial partitioning) without loading the full `FeatureCollection` or `Grafo` into RAM.
- Replace sequential auto-increment vertex IDs during chunk generation with deterministic 64-bit coordinate-packed vertex IDs (6-decimal-place precision), eliminating the global in-memory vertex deduplication dictionary.
- Introduce a compact binary chunk storage format (`chunk_{linha}_{coluna}.bin`) alongside `mapa_info.json` (with format metadata) so chunk generation and on-demand loading avoid large JSON serialization/deserialization memory spikes.
- Update `ChunkLoader` to stream-read binary chunks directly into `Grafo` while preserving backward compatibility with legacy `.json` chunks (such as `GeradorMalhaBhMock` and existing tests).
- Support finer/configurable grid partitioning (and safe cache invalidation when format version or grid dimensions change) so dense urban chunks in multi-gigabyte maps remain small and fast to load.

## Capabilities

### New Capabilities
- `geojson-streaming-ingestion`: Streaming, bounded-memory parsing of large GeoJSON `FeatureCollection` files with on-the-fly drivable-way filtering, deterministic coordinate-packed vertex IDs, and two-pass spatial partitioning to disk.
- `chunk-cache-storage`: Compact binary chunk file format (`chunk_{linha}_{coluna}.bin`), `mapa_info.json` format versioning, per-chunk deduplication/finalization, and streaming `ChunkLoader` deserialization with legacy `.json` fallback.

### Modified Capabilities
- *(None — no existing specs in `openspec/specs/` yet.)*

## Impact

- **Backend Parsing & Geoprocessing**: `Calculon/Parsing/` (new streaming reader / deterministic ID helper), `Calculon/Geoprocessamento/GeradorCacheGeoJson.cs`, `Calculon/Geoprocessamento/ChunkCacheDtos.cs`, and `Calculon/Geoprocessamento/ChunkLoader.cs`.
- **Startup & Configuration**: `Calculon/Program.cs` (cache generation options and logging).
- **Dependencies**: No new external NuGet packages required (uses built-in `System.Text.Json.Utf8JsonReader` and `System.IO.BinaryReader`/`BinaryWriter`).
- **Compatibility**: Public API of `ChunkLoader` (`EnsureLoaded`, `EnsureRegionLoaded`, `Carregar`, `ObterMetadados`, `BlocosCarregados`) remains unchanged; legacy `.json` chunk directories continue to load.
