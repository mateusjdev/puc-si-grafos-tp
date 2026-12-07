import type { PoiItem } from "~/types/map";

export interface PoiPanelProps {
  pois: PoiItem[];
  maxPois: number;
  isCalculatingRoute: boolean;
  routeDistanceMeters: number | null;
  onRemovePoi: (localId: string) => void;
  onClearAll: () => void;
  onCalculateRoute: () => void;
}

function formatCoordinate(value: number): string {
  return value.toFixed(5);
}

function formatDistance(meters: number): string {
  if (meters < 1000) {
    return `${Math.round(meters)} m`;
  }
  return `${(meters / 1000).toFixed(2)} km`;
}

function getBadgeColorClass(index: number): string {
  if (index === 0) return "bg-emerald-600";
  if (index === 1) return "bg-rose-600";
  return "bg-blue-600";
}

/**
 * Floating top-left panel for listing marked POIs, showing vertex snapping status,
 * triggering route calculation, and clearing markers.
 */
export function PoiPanel({
  pois,
  maxPois,
  isCalculatingRoute,
  routeDistanceMeters,
  onRemovePoi,
  onClearAll,
  onCalculateRoute,
}: PoiPanelProps) {
  const allPoisResolved =
    pois.length >= 2 && pois.every((poi) => poi.status === "resolved" && poi.vertice);
  const canCalculateRoute = allPoisResolved && !isCalculatingRoute;
  const hasAnySelection = pois.length > 0 || routeDistanceMeters !== null;
  const isLimitReached = pois.length >= maxPois;

  return (
    <aside
      aria-label="Pontos de Interesse"
      className="absolute top-4 left-4 z-[1000] w-80 max-w-[calc(100vw-2rem)] rounded-xl border border-slate-200/80 bg-white/95 p-4 text-slate-900 shadow-lg backdrop-blur-md"
    >
      <div className="mb-3 flex items-center justify-between gap-2">
        <h2 className="text-sm font-semibold tracking-tight text-slate-900">
          Pontos de Interesse
        </h2>
        <span className="rounded-full bg-slate-100 px-2 py-0.5 text-xs font-medium text-slate-600">
          {pois.length}/{maxPois}
        </span>
      </div>

      {pois.length === 0 ? (
        <p className="rounded-lg border border-dashed border-slate-200 bg-slate-50/80 px-3 py-3 text-xs leading-relaxed text-slate-600">
          Clique no mapa para marcar até {maxPois} pontos de interesse.
        </p>
      ) : (
        <ul className="space-y-2">
          {pois.map((poi, index) => {
            const isResolving = poi.status === "resolving" || !poi.vertice;
            const displayCoords = poi.vertice
              ? { latitude: poi.vertice.latitude, longitude: poi.vertice.longitude }
              : poi.clickedCoordinates;

            return (
              <li
                key={poi.localId}
                className="flex items-start gap-2.5 rounded-lg border border-slate-200 bg-slate-50/70 p-2.5"
              >
                <span
                  className={`mt-0.5 flex h-5 w-5 shrink-0 items-center justify-center rounded-full text-[11px] font-bold text-white ${getBadgeColorClass(index)}`}
                >
                  {index + 1}
                </span>

                <div className="min-w-0 flex-1">
                  {isResolving ? (
                    <p className="flex items-center gap-1.5 text-xs font-medium text-blue-700">
                      <span className="inline-block h-2 w-2 animate-pulse rounded-full bg-blue-600" />
                      Localizando vértice (1 km)...
                    </p>
                  ) : (
                    <p className="truncate text-xs font-semibold text-slate-800">
                      {poi.vertice?.nomeRua ?? "Via sem nome"}
                    </p>
                  )}

                  <p className="mt-0.5 font-mono text-[11px] text-slate-600">
                    {formatCoordinate(displayCoords.latitude)},{" "}
                    {formatCoordinate(displayCoords.longitude)}
                  </p>
                </div>

                <button
                  type="button"
                  onClick={() => onRemovePoi(poi.localId)}
                  aria-label={`Remover POI ${index + 1}`}
                  title="Remover POI"
                  className="flex h-6 w-6 shrink-0 cursor-pointer items-center justify-center rounded-md text-slate-400 transition-colors hover:bg-slate-200/80 hover:text-slate-700"
                >
                  ×
                </button>
              </li>
            );
          })}
        </ul>
      )}

      {isLimitReached && (
        <p className="mt-2 text-[11px] text-slate-500">
          Limite de {maxPois} POIs atingido. Remova um ponto para marcar outro.
        </p>
      )}

      {routeDistanceMeters !== null && (
        <div className="mt-3 flex items-center justify-between rounded-lg border border-blue-200 bg-blue-50/90 px-3 py-2 text-xs text-blue-900">
          <span className="font-medium">Distância (reta simulada)</span>
          <span className="font-semibold">{formatDistance(routeDistanceMeters)}</span>
        </div>
      )}

      <div className="mt-3 flex items-center gap-2">
        <button
          type="button"
          onClick={onCalculateRoute}
          disabled={!canCalculateRoute}
          className="flex-1 cursor-pointer rounded-lg bg-blue-600 px-3 py-2 text-xs font-semibold text-white transition-colors hover:bg-blue-700 disabled:cursor-not-allowed disabled:bg-slate-200 disabled:text-slate-400"
        >
          {isCalculatingRoute ? "Calculando..." : "Calcular Rota"}
        </button>

        <button
          type="button"
          onClick={onClearAll}
          disabled={!hasAnySelection}
          className="cursor-pointer rounded-lg border border-slate-200 bg-white px-3 py-2 text-xs font-medium text-slate-700 transition-colors hover:bg-slate-100 disabled:cursor-not-allowed disabled:border-slate-100 disabled:text-slate-300"
        >
          Limpar
        </button>
      </div>
    </aside>
  );
}
