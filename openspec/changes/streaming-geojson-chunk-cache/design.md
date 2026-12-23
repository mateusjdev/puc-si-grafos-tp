# Design

## Context

See `proposal.md` for motivation. Today, `GeradorCacheGeoJson.GarantirCache` invokes `GeoJsonParser.ParseArquivo`, which calls `JsonSerializer.Deserialize<GeoJsonFeatureCollection>(stream)` in `GeoJsonFileReader`, builds the full `Grafo` in `TransformacaoDados` (holding a `Dictionary<string, Vertice>` keyed by `F6` coordinate strings), and then duplicates the entire graph into chunk dictionaries in `GeradorCacheGeoJson.ExportarGrafoParaChunks` before writing `chunk_{r}_{c}.json` via `File.WriteAllText`.

In `Program.cs`, `ChunkLoader` is registered as a singleton and consumed only through its public API (`EnsureLoaded`, `EnsureRegionLoaded`, `Carregar`, `ObterMetadados`, `BlocosCarregados`). Existing unit tests and `GeradorMalhaBhMock` still produce legacy `.json` chunks.

## Goals / Non-Goals

**Goals:**
- Keep peak RAM bounded (proportional to a single chunk + small I/O buffers, e.g., ~50–200 MB) even for multi-gigabyte (3 GB+) GeoJSON files.
- Eliminate all global in-memory `FeatureCollection`, `Grafo`, and vertex-deduplication dictionaries during chunk cache generation.
- Speed up both chunk writing and on-demand `ChunkLoader` reads using a compact binary format with zero new NuGet dependencies.
- Preserve backward compatibility with legacy `.json` chunk directories (`GeradorMalhaBhMock` and existing tests).

**Non-Goals:**
- Replacing `GeoJsonParser.ParseArquivo` / `ParseJson` for small in-memory unit tests (those can remain intact for existing callers).
- Changing routing algorithms (`DijkstraSolver`, `BellmanFordSolver`, `VrpTspOptimizer`) or the `ChunkLoader` public method signatures.
- Introducing external database engines (SQLite, DuckDB, etc.).

## Decisions

### 1. Deterministic 64-bit Coordinate-Packed Vertex IDs
- **Choice**: Quantize `latitude` and `longitude` to 6 decimal places (`1e-6` degrees, ~11 cm precision, matching the existing `F6` precision in `TransformacaoDados`):
  - `latE6 = (long)Math.Round(latitude * 1_000_000.0, MidpointRounding.AwayFromZero)` in `[-90_000_000, +90_000_000]`
  - `lonE6 = (long)Math.Round(longitude * 1_000_000.0, MidpointRounding.AwayFromZero)` in `[-180_000_000, +180_000_000]`
  - `id = ((latE6 + 90_000_000L) << 29) | (lonE6 + 180_000_000L)`
- **Rationale**: Bijective, collision-free, always positive `long`, O(1) to compute, and requires **0 bytes** of global state. Two roads meeting at the same intersection automatically share the same vertex ID across independent streaming passes and chunks.
- **Alternatives considered**:
  - Keeping auto-increment `_proximoIdVertice` with an external disk-backed hash table / SQLite table: adds complexity and I/O overhead with no benefit since vertex IDs are internal `long` identifiers.

### 2. Forward-Only Streaming GeoJSON Reader (`Utf8JsonReader` + per-feature `JsonDocument`)
- **Choice**: Implement a streaming enumerator (`GeoJsonStreamingReader`) that reads a `FileStream` in buffered chunks (e.g., 256 KB–1 MB `ArrayPool<byte>` buffer) using `Utf8JsonReader` to locate `"type": "FeatureCollection"` and iterate elements of `"features"` one by one, parsing each single feature into a short-lived `GeoJsonFeature` (or `JsonElement`) and immediately discarding it after processing.
- **Rationale**: `System.Text.Json.JsonSerializer.Deserialize` on a `FeatureCollection` materializes the entire DOM/object graph in RAM. Streaming one feature at a time keeps parser memory flat regardless of whether the file is 5 MB or 5 GB.
- **Alternatives considered**:
  - `JsonSerializer.DeserializeAsyncEnumerable`: only works when the JSON root itself is an array, whereas GeoJSON wraps `"features": [...]` inside a root object.

### 3. Two-Pass Partitioning + Per-Chunk Finalization
- **Choice**:
  - **Pass 1 (Bounding Box)**: Stream features, filter with `ConversorAtributos.ViaTrafegavel`, validate `LineString` coordinates, and track only `(minLat, maxLat, minLong, maxLong)`.
  - **Pass 2 (Partition to Staging)**: Stream features again, compute deterministic vertex IDs and directed edges (reusing `ConversorAtributos` and `ConversorGeometria`), and append compact binary records to per-chunk staging files in a temporary `.staging/` subdirectory. Use a bounded pool of open `BinaryWriter` handles (or LRU handle cache if `blocosLinhas * blocosColunas` exceeds a safe OS file-descriptor limit, e.g., 128).
  - **Pass 3 (Finalize One Chunk at a Time)**: For each non-empty staging file, read its records into a local `Dictionary<long, (double Lat, double Lon)>` and deduplicated edge list, write `chunk_{r}_{c}.bin`, accumulate `TotalVertices` / `TotalArestas` (or count unique home-cell vertices so `mapa_info.json` totals stay accurate), and delete the staging file.
- **Rationale**: Guarantees peak memory is bounded by the largest single chunk rather than the whole map.
- **Alternatives considered**:
  - Single-pass with fixed world bounding box: wastes grid resolution on empty space and concentrates the entire city into 1–2 chunks.

### 4. Binary Chunk Format (`chunk_{linha}_{coluna}.bin`) + `mapa_info.json` Versioning
- **Choice**: Add optional `formato` (`"bin"` | `"json"`) and `versaoFormato` (`1`) fields to `MapaInfoJsonDto` and `CacheGeoJsonMetaDto`.
  - Binary layout (little-endian `BinaryWriter`/`BinaryReader`):
    - Header: 4-byte magic `"CCHK"`, `int32 version = 1`, `int32 linha`, `int32 coluna`, `int32 vertexCount`, `int32 edgeCount`
    - Vertices (`vertexCount` times): `int64 id`, `double lat`, `double lon` (24 bytes/vertex)
    - Edges (`edgeCount` times): `int64 origemId`, `int64 destinoId`, `double distancia`, `double tempo`, `double velocidadeMaxima`, `int32 quantidadeFaixas`, `string tipoVia` (length-prefixed UTF-8)
  - `ChunkLoader` checks `mapa_info.json`: if `formato == "bin"`, it reads `chunk_{r}_{c}.bin` directly into `Grafo` via `BinaryReader`; otherwise it falls back to `chunk_{r}_{c}.json`.
- **Rationale**: 3–5x smaller on disk than JSON, zero intermediate `ChunkJsonDto` list allocations in `ChunkLoader`, and 100% backward-compatible with `GeradorMalhaBhMock` and existing JSON-based unit tests.

### 5. Finer Configurable Grid Resolution
- **Choice**: Keep `Mapa:BlocosLinhas` and `Mapa:BlocosColunas` configurable in `Program.cs` (and `GeradorCacheGeoJson.GarantirCache`), and allow larger grids (e.g., `32x32` or `64x64`) cleanly by using a bounded open-file-handle pool in Pass 2 so large grid counts never hit OS file descriptor limits.

## Risks / Trade-offs

- **Two disk reads of the 3 GB GeoJSON** → Sequential disk reads on SSD/NVMe take only a few seconds and are vastly faster than swap thrashing or OOM.
- **Dense single chunk if grid is too coarse (e.g., `8x8` on a 3 GB file)** → Mitigated by supporting finer grids (`32x32`+) with a bounded staging file-handle cache; `Program.cs` / docs can recommend higher grid values for multi-GB files.
- **Partial/interrupted cache generation** → Mitigated by writing `.geojson_cache_meta.json` and `mapa_info.json` only after all chunks are finalized, and cleaning `.staging/` on startup/failure.
- **Coordinate rounding precision** → `1e-6` degrees matches the existing `F6` rounding in `TransformacaoDados`, preserving identical intersection deduplication semantics.
