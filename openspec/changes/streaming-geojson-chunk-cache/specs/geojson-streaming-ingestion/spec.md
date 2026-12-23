# Spec Delta

## Purpose

Defines bounded-memory streaming ingestion of large OpenStreetMap GeoJSON `FeatureCollection` files so road networks of multi-gigabyte scale can be filtered, identified, and spatially partitioned without loading the entire document or graph into RAM.

## ADDED Requirements

### Requirement: Bounded-memory streaming GeoJSON parsing
The system SHALL parse GeoJSON `FeatureCollection` inputs incrementally one feature at a time without materializing the full feature collection or full road graph in memory.

#### Scenario: Large multi-gigabyte GeoJSON ingestion
- **WHEN** a multi-gigabyte GeoJSON `FeatureCollection` file is provided for chunk cache preparation
- **THEN** the system reads features incrementally in bounded memory and completes chunk generation without exhausting RAM

#### Scenario: Non-drivable features are discarded immediately
- **WHEN** the input stream contains features whose road attributes are not drivable (such as footways, cycleways, or buildings)
- **THEN** the system discards those features immediately during streaming without retaining their geometry or properties in memory

#### Scenario: Resilient vs strict error handling during streaming
- **WHEN** an individual feature has invalid geometry or road attributes
- **THEN** in resilient mode (`modoEstrito = false`) the system ignores the invalid feature, increments the ignored-error count, and continues streaming
- **AND** in strict mode (`modoEstrito = true`) the system aborts immediately with a GeoJSON parse exception

#### Scenario: Invalid root structure
- **WHEN** the input file is not a valid JSON object with `"type": "FeatureCollection"` and a `"features"` array
- **THEN** the system rejects the input with an invalid GeoJSON format error

### Requirement: Deterministic coordinate-based vertex identity
The system SHALL derive each vertex identifier deterministically from its quantized geographic coordinates (6 decimal places of latitude and longitude) so shared intersections receive the same identifier without requiring a global in-memory vertex lookup table.

#### Scenario: Shared intersection across separate features
- **WHEN** two distinct road features share a coordinate that rounds to the same 6-decimal-place `(latitude, longitude)` pair
- **THEN** both features produce the exact same positive 64-bit vertex identifier

#### Scenario: Distinct coordinates produce distinct identifiers
- **WHEN** two coordinates differ after rounding to 6 decimal places
- **THEN** they produce distinct positive 64-bit vertex identifiers

#### Scenario: Degenerate collapsed segments are skipped
- **WHEN** consecutive points in a road geometry collapse to the same quantized vertex identifier
- **THEN** the system does not emit self-loop edges or orphan vertices

### Requirement: Two-pass spatial partitioning
The system SHALL determine the road network bounding box in a first streaming pass over drivable features and partition vertices and directed edges into spatial grid cells in a second streaming pass, including destination vertices for edges that cross chunk boundaries.

#### Scenario: Empty drivable road network
- **WHEN** the first streaming pass finds zero valid drivable vertices
- **THEN** the system fails before overwriting an existing valid cache directory

#### Scenario: Cross-boundary edge preservation
- **WHEN** a directed edge starts in chunk `(r1, c1)` and ends in a different chunk `(r2, c2)`
- **THEN** chunk `(r1, c1)` contains the edge along with both its origin and destination vertices so the chunk can be loaded independently
