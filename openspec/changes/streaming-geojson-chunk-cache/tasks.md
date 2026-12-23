# Tasks

## 1. Deterministic Vertex IDs & Streaming GeoJSON Reader

- [x] 1.1 Implement deterministic 64-bit coordinate-packed vertex ID helper (6-decimal-place quantization of `(latitude, longitude)` into a positive collision-free `long`) in `Calculon/Parsing/` and verify with unit tests covering shared intersections, distinct nearby coordinates, and boundary coordinates (`±90`, `±180`).
- [x] 1.2 Implement `GeoJsonStreamingReader` using `Utf8JsonReader` + pooled byte buffers to enumerate `GeoJsonFeature` items one at a time from a `Stream`/file while validating `"type": "FeatureCollection"` and `"features"`, and verify with unit tests covering valid streams, large/multi-chunk buffers, malformed JSON, and invalid root types.

## 2. Binary Chunk Format & ChunkLoader Support

- [x] 2.1 Extend `MapaInfoJsonDto` in `Calculon/Geoprocessamento/ChunkCacheDtos.cs` with optional `Formato` (`"bin"` | `"json"`) and `VersaoFormato` fields, and implement binary chunk writer/reader helpers (`"CCHK"` magic, version 1, vertices, edges); verify round-trip serialization/deserialization with unit tests.
- [x] 2.2 Update `ChunkLoader` in `Calculon/Geoprocessamento/ChunkLoader.cs` to detect `Formato == "bin"` in `mapa_info.json` and stream-read `chunk_{linha}_{coluna}.bin` directly into `Grafo` while keeping legacy `.json` fallback intact; verify with unit tests covering binary loading, idempotent reload, cross-boundary vertices, missing cells, and legacy `.json` compatibility.

## 3. Two-Pass Streaming Chunk Cache Generator

- [x] 3.1 Refactor `GeradorCacheGeoJson.GarantirCache` in `Calculon/Geoprocessamento/GeradorCacheGeoJson.cs` to run Pass 1 (streaming bounding-box scan filtering `ViaTrafegavel` and handling `modoEstrito`), Pass 2 (streaming spatial partition into `.staging/` binary files using deterministic vertex IDs and a bounded open-handle pool), and Pass 3 (per-chunk deduplication, `.bin` finalization, staging cleanup, and atomic `mapa_info.json` + `.geojson_cache_meta.json` write).
- [x] 3.2 Update cache invalidation in `GeradorCacheGeoJson` to include format version and grid dimensions and clean both `.bin` and `.json` files plus leftover `.staging/` directories; verify with unit tests covering cache hit, invalidation on format/grid/file change, empty drivable network error, and resilient vs strict mode.

## 4. End-to-End Verification

- [x] 4.1 Run the full backend test suite (`dotnet test src/backend/Calculon/Calculon.sln`) and verify all existing and new tests pass with zero regressions.
- [x] 4.2 Add and run a large synthetic GeoJSON streaming benchmark/integration test (e.g., hundreds of thousands of features) verifying bounded memory usage, accurate `mapa_info.json` totals, and successful route queries via `ChunkLoader`.
