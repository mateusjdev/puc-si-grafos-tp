# AGENTS.md — Calculon Frontend

## Project Overview
**Calculon** is an urban map viewer and route optimization tool (academic Graph Algorithms project).
- **Backend**: C# custom graph engine (no external graph libraries) + GeoJSON parser.
- **Frontend** (`src/frontend`): React Router v8 (SPA mode) + React 19 + TypeScript + Tailwind CSS v4 + Leaflet.js (`OpenStreetMap` tiles).
- **Docs**: Architecture, MVP, and API specs live in `../../docs/` (in Portuguese):
  - `../../docs/01_contexto.md` — Project requirements & academic constraints.
  - `../../docs/05_mvp.md` — MVP scope & future features.
  - `../../docs/api/main.tsp` — TypeSpec HTTP API contract.

## Commands
Use **`pnpm`** (not `npm` or `yarn`):
```bash
pnpm install      # Install dependencies
pnpm dev          # Start Vite + React Router dev server
pnpm typecheck    # Run react-router typegen && tsc
pnpm build        # Production build
pnpm start        # Serve production build
```

## Architecture & Key Files
- `react-router.config.ts`: `ssr: false` (SPA mode). Do not add SSR-only loaders/actions.
- `app/routes.ts` & `app/routes/home.tsx`: App entry route (`Calculon`).
- `app/components/Map.tsx`: Reusable Leaflet map component.
  - Uses dynamic/client-only Leaflet initialization (`useEffect` + `useRef`) to avoid `window` issues.
  - Defaults to Belo Horizonte (`[-19.9191, -43.9386]`, zoom `13`).
  - Exposes `center`, `zoom`, `bounds` (`MapBounds`), `onClick`, and `onMapReady`.
- `app/app.css`: Tailwind CSS v4 entry point.

## Backend API Contract (`../../docs/api/main.tsp`)
Service namespace: `Calculon`. Key endpoints & DTOs:
- `GET /obter-info-mapa` → `InfoMapaDTO` (`totalVertices`, `totalArestas`, `boundingBox: { minLat, maxLat, minLong, maxLong }`). Use `boundingBox` with `map.fitBounds()`.
- `GET /no-mais-proximo?coordenada=...` → `VerticeDTO` (`id`, `coordenadas: { latitude, longitude }`). Snaps a clicked coordinate to the nearest graph vertex.
- `POST /calcular-rota` (body: `Coordenadas[]`) →
  - `200 RotaCalculadaDTO`: `sucesso: true`, `conectado: true`, `distanciaTotalMetros`, `tempoTotalSegundos`, `caminho: Coordenadas[]`, `metricas: MetricasDTO` (`tempoExecucaoMs`, `verticesVisitados`, `arestasExploradas`, `memoriaEstimadaKB`).
  - `400 RotaInvalidaDTO`: `sucesso: false`, `conectado: false`, `mensagem`.

## MVP & Roadmap (`../../docs/05_mvp.md`)
- **MVP**:
  - Capture 2+ POI clicks on the Leaflet map.
  - Display OSM base layer and optimized route (`L.polyline`).
- **Planned Features**:
  - Route criteria toggle: shortest distance (meters) vs. fastest time (seconds).
  - Execution metrics panel (time, visited vertices, explored edges, estimated memory).
  - Algorithm selector (Dijkstra, Bellman-Ford, A*).
  - POI search/filtering and road hierarchy (`highway`) layer toggles.

## Guardrails for AI Agents
1. **SPA Mode Only**: `ssr: false` is set in `react-router.config.ts`. Keep all browser/DOM APIs client-side.
2. **Leaflet Pattern**: Always initialize/manipulate `leaflet` inside `useEffect` (or `onMapReady`) and import types with `import type * as Leaflet from "leaflet"`.
3. **Type Safety**: Run `pnpm typecheck` after making changes to routes, components, or types.
4. **Styling**: Use Tailwind CSS v4 utility classes; avoid adding separate CSS files unless necessary.
5. **Path Alias**: `~/` maps to `app/` (configured in `tsconfig.json`).
