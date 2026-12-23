# Spec Delta

## Purpose

Defines the compact binary chunk cache format, metadata versioning, per-chunk finalization, and streaming on-demand chunk loading with backward compatibility for legacy JSON chunk directories.

## ADDED Requirements

### Requirement: Compact binary chunk storage format
The system SHALL store generated spatial chunks in a compact binary format (`chunk_{linha}_{coluna}.bin`) paired with a JSON metadata file (`mapa_info.json`) that records the grid dimensions, bounding box, totals, and chunk format version.

#### Scenario: Binary chunks generated with metadata
- **WHEN** chunk cache generation completes for a GeoJSON source
- **THEN** the cache directory contains `mapa_info.json` declaring the binary chunk format and version, plus one `chunk_{linha}_{coluna}.bin` file for each non-empty grid cell

#### Scenario: Per-chunk bounded-memory finalization
- **WHEN** temporary partitioned chunk data is finalized into `.bin` files
- **THEN** the system deduplicates vertices and edges one chunk at a time, writes the final `.bin` file, and removes temporary staging files before completion

### Requirement: Cache invalidation on source, grid, or format change
The system SHALL reuse an existing chunk cache only when the source file path, size, last-modified timestamp, grid dimensions, and chunk format version all match the current request.

#### Scenario: Cache hit with matching metadata
- **WHEN** chunk preparation is requested for an unchanged GeoJSON file with identical grid dimensions and format version
- **THEN** the system reuses the existing cache without re-reading the GeoJSON file

#### Scenario: Cache rebuild on format or grid change
- **WHEN** the format version or grid dimensions (`blocosLinhas`, `blocosColunas`) differ from the cached metadata
- **THEN** the system cleans previous chunk files (`.bin` and `.json`) and regenerates the cache

### Requirement: Streaming binary chunk loading with legacy JSON fallback
The system SHALL load binary chunks directly into the active graph without intermediate full-chunk JSON deserialization, while remaining able to load legacy `.json` chunk directories that do not declare the binary format.

#### Scenario: Loading a binary chunk on demand
- **WHEN** a spatial region is requested from a cache directory using the binary format
- **THEN** the loader reads only the required `chunk_{linha}_{coluna}.bin` files, inserts vertices and edges idempotently into the graph, and preserves edge distance, travel time, speed, road type, and lane count

#### Scenario: Loading a legacy JSON chunk directory
- **WHEN** a cache directory contains `mapa_info.json` without a binary format declaration (or declaring JSON format) and `chunk_{linha}_{coluna}.json` files
- **THEN** the loader reads the `.json` chunk files with existing behavior

#### Scenario: Missing chunk cell is treated as empty
- **WHEN** a requested `(linha, coluna)` cell has no chunk file on disk
- **THEN** the loader marks the cell as loaded without error
