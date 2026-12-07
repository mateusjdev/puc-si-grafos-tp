# AGENTS.md — Calculon Backend

Context guide for AI agents working in `src/backend/Calculon` (Urban Route Optimization backend for **Algoritmos em Grafos — 2/2026, PUC**).

## 1. Hard Academic & Repo Rules

- **No external graph/algorithm libraries**: All graph structures and routing/connectivity algorithms (`Grafo`, `ListaDeAdjacencia`, BFS/DFS, Dijkstra, Bellman-Ford, TSP/VRP, A*) **must** be implemented from scratch in C#. Never add NuGet packages like QuickGraph, QuikGraph, or graph wrappers. (External libraries are only permitted for standalone benchmarking comparisons, never in core logic.)
- **Keep `[Obsolete]` `Aresta` constructor**: Do not delete the 7-parameter `[Obsolete]` constructor in `Calculon/Core/Aresta.cs` — other branches depend on it.
- **Naming & Language**: Use **Portuguese (`pt-BR`)** for domain classes, methods, properties, XML doc comments, and inline comments. Commit prefixes follow conventional style seen in git history (e.g., `feat(etapa2): ...`, `refac(etapa2): ...`, `test: ...`).
- **Git Branching**: Target `dev` as the base branch. Do not push or merge directly to `main`.

## 2. Tech Stack & Commands

- **Runtime / SDK**: .NET 9 (`net9.0`), ASP.NET Core Web API (`Microsoft.AspNetCore.OpenApi` 9.0.23), `Nullable=enable`, `ImplicitUsings=enable`.
- **Tests**: MSTest (`MSTest` 3.6.4, `Microsoft.NET.Test.Sdk` 17.12.0).
- **HTTP Profile**: `http://localhost:5078` (`Calculon/Properties/launchSettings.json`).

Run from `src/backend/Calculon`:

```powershell
dotnet build Calculon/Calculon.csproj --nologo   # Build API only
dotnet test --nologo                             # Build & run CalculonTests (currently blocked; see §6)
dotnet run --project Calculon/Calculon.csproj    # Start API at http://localhost:5078
```

## 3. Repository & Project Layout

- Repo docs (`../../../docs/`):
  - `01_contexto.md` — Academic specification, constraints, LaTeX SBC report requirements.
  - `05_mvp.md` — MVP scope vs. future features.
  - `14_etapa1_divisao_tarefas.md` & `15_etapa1_planejamento.md` — Unified UML architecture, task split, REST API/DTO contracts.
- Backend solution (`src/backend/Calculon/Calculon.sln`):
  - `Calculon/Program.cs` — Minimal hosting setup: `AddControllers()`, `AddOpenApi()`, DI (`AddScoped<Util>()`), `MapControllers()`.
  - `Calculon/Controllers/ControladorRotas.cs` — `[Route("api/rota")]` stub with `GET /api/rota/ping`.
  - `Calculon/Core/` — Graph primitives: `Grafo`, `Vertice`, `Aresta`, `ListaDeAdjacencia`, `ETipoPeso`, `Util`.
  - `Calculon/Algoritmos/` — Strategy routing engine: `IAlgoritmo`, `Resultado`, `ResultadoCaminhoMinimo`, `ResultadoRota`, `DijkstraSolver`, `VrpTspOptimizer`, `MotorDeAlgoritmos`.
  - `CalculonTests/` — MSTest suites mirroring `Core/`, `Algoritmos/`, plus `ExemplosUteis/` (`CaminhoMinimoTests`, `RotaMinima`).

## 4. Architecture & Key Contracts (Current on `dev`)

- **Directed Sparse Graph (`Calculon/Core/`)**:
  - `Vertice(long id, double latitude, double longitude)` — Immutable geographic node (`Id` uses OSM node IDs / `long`).
  - `Aresta` — Directed edge (`Origem`, `Destino`, `Distancia`, `Tempo`, `VelocidadeMaxima`, `TipoVia`, `QuantidadeFaixas` defaulting to `-1`). Bidirectional streets require adding **two** directed edges (`u -> v` and `v -> u`).
  - `ETipoPeso` — `Distancia` | `Tempo`, selected via `aresta.GetPeso(ETipoPeso)`.
  - `ListaDeAdjacencia` — `Dictionary<long, List<Aresta>>`; `ObterVizinhos(id)` returns a defensive copy.
  - `Grafo` — Stores `Dictionary<long, Vertice>` + `ListaDeAdjacencia`. `AdicionarAresta` silently ignores edges whose `Origem` or `Destino` is not registered. `ObterVertices()` and `ObterVizinhos()` return defensive copies.
- **Routing Engine (`Calculon/Algoritmos/`)**:
  - Pattern: **Strategy** (`IAlgoritmo.Executar(Grafo g, long origem)` -> `Resultado`) orchestrated by `MotorDeAlgoritmos`.
  - `DijkstraSolver(ETipoPeso tipoPeso, long? destino = null)` — Cut formulation (`corte(S)`), supports optional early stop when `destino` enters `S`. Throws `ArgumentException` if `origem` is missing and `InvalidOperationException` on negative edge weights. Complexity is currently $O(V \cdot (V + E))$.
  - `ResultadoCaminhoMinimo` — Holds `Origem`, `Dist`, `Pred` (`Origem` has no entry in `Pred`), and `CicloNegativo` (reserved for `BellmanFordSolver`). Helpers: `DistanciaAte(destino)` (`PositiveInfinity` if unreachable) and `CaminhoAte(destino)`.
  - `VrpTspOptimizer(ETipoPeso tipoPeso, IReadOnlyList<long> pois, bool retornarAOrigem = false)` — Nearest Neighbor heuristic calling `DijkstraSolver` per step; returns `ResultadoRota(Ordem, CustoTotal)`. Sets `CustoTotal = double.PositiveInfinity` if any POI is unreachable.
  - `MotorDeAlgoritmos` — Exposes `CalcularCaminho(...)`, `ResolverRota(...)`, and `MatrizDistancias(g, pois, tipo)`.

## 5. Implemented vs. Planned MVP (`../../../docs/`)

| Component | Status on `dev` | Target / Spec in `docs/` |
|---|---|---|
| `Grafo`, `Vertice`, `Aresta`, `ListaDeAdjacencia`, `ETipoPeso` | Implemented | Planar road graph (`E = O(V)`), dual weights (meters, theoretical seconds) |
| `DijkstraSolver`, `VrpTspOptimizer`, `MotorDeAlgoritmos` | Implemented | Primary shortest path + Nearest Neighbor multi-POI routing |
| `ControladorRotas` (`GET /api/rota/ping`) | Stub only | Full `GET /api/rota` (or `RouteApiController`) with `RouteRequestDTO`, `RouteResultDTO`, `MetricsDTO` |
| `GeoJsonParser` | **Missing on `dev`** | Parse OSM GeoJSON `LineString` features; handle `oneway`, `maxspeed`, `highway`, `lanes` |
| `BfsDfsConectividade` | **Missing on `dev`** | Pre-check reachability/connected component before running routing |
| `BellmanFordSolver` | **Missing on `dev`** | Comparative baseline for benchmarking; sets `ResultadoCaminhoMinimo.CicloNegativo` |
| `SpatialNearestNodeFinder` | **Missing on `dev`** | Snap GPS `(lat, lon)` clicks to nearest graph `Vertice` via Haversine distance |
| Metrics (`Stopwatch`, explored nodes, memory) | **Missing on `dev`** | Execution telemetry for frontend panel & SBC report benchmarks |
| Future (post-MVP) | Not started | A* with geographic heuristic, highway type penalties/filters |

*Note*: Other remote branches (`feat/etapa2-controller`, `feat/ui`, `poc`) exist; check them before reimplementing overlapping controller/parser work.

## 6. Known Pitfalls on `dev`

1. **`CalculonTests` compile failure**: `CalculonTests/Core/ArestaTests.cs` line 25 passes `null` for `quantidadeFaixas` (`CS1503`), whereas `Aresta.QuantidadeFaixas` is now `int` (default `-1`, not `int?`). `Calculon.csproj` builds cleanly, while `dotnet test` currently fails on `CalculonTests`.
2. **`Aresta` constructor computes `Tempo` before `VelocidadeMaxima`**: In both constructors of `Calculon/Core/Aresta.cs`, `Tempo = Distancia / VelocidadeMaxima;` runs **before** `VelocidadeMaxima = velocidadeMaxima;`. Because `VelocidadeMaxima` is still `0` at that moment, `Tempo` evaluates to `Infinity` (or `NaN` when `Distancia == 0`), and the `[Obsolete]` constructor ignores its `tempo` parameter. Any `ETipoPeso.Tempo` tests or callers will see `Infinity`/`NaN` until that assignment order is fixed.
3. **`Calculon.http` template**: Still points to `/weatherforecast/` (unused leftover from template).
