import type { AlgoritmoRota, PoiItem, TipoPeso } from "~/types/map";

export interface PoiPanelProps {
  pois: PoiItem[];
  maxPois: number;
  criterio: TipoPeso;
  algoritmo: AlgoritmoRota;
  isCalculatingRoute: boolean;
  isRunningBenchmark: boolean;
  hasRouteResult: boolean;
  onChangeCriterio: (criterio: TipoPeso) => void;
  onChangeAlgoritmo: (algoritmo: AlgoritmoRota) => void;
  onRemovePoi: (localId: string) => void;
  onClearAll: () => void;
  onCalculateRoute: () => void;
  onRunBenchmark: () => void;
}

function formatCoordinate(value: number): string {
  return value.toFixed(5);
}

function getBadgeColorClass(index: number): string {
  if (index === 0) return "bg-emerald-600";
  if (index === 1) return "bg-rose-600";
  return "bg-blue-600";
}

interface SegmentedOption<T extends string> {
  value: T;
  label: string;
}

function SegmentedSelector<T extends string>({
  label,
  ariaLabel,
  value,
  options,
  onChange,
}: {
  label: string;
  ariaLabel: string;
  value: T;
  options: Array<SegmentedOption<T>>;
  onChange: (nextValue: T) => void;
}) {
  return (
    <div>
      <span className="mb-1 block text-[11px] font-medium text-slate-600">
        {label}
      </span>
      <div
        role="group"
        aria-label={ariaLabel}
        className="grid grid-cols-2 gap-1 rounded-lg bg-slate-100 p-1"
      >
        {options.map((option) => {
          const isSelected = value === option.value;
          return (
            <button
              key={option.value}
              type="button"
              aria-pressed={isSelected}
              onClick={() => onChange(option.value)}
              className={`cursor-pointer rounded-md px-2 py-1 text-[11px] font-medium transition-colors ${
                isSelected
                  ? "bg-white text-slate-900 shadow-xs"
                  : "text-slate-600 hover:text-slate-900"
              }`}
            >
              {option.label}
            </button>
          );
        })}
      </div>
    </div>
  );
}

const CRITERIO_OPTIONS: Array<SegmentedOption<TipoPeso>> = [
  { value: "Distancia", label: "Menor distância" },
  { value: "Tempo", label: "Menor tempo" },
];

const ALGORITMO_OPTIONS: Array<SegmentedOption<AlgoritmoRota>> = [
  { value: "Dijkstra", label: "Dijkstra" },
  { value: "BellmanFord", label: "Bellman-Ford" },
];

/**
 * Floating top-left panel for listing marked POIs, showing vertex snapping status,
 * selecting routing criterion and algorithm, triggering route calculation, and clearing markers.
 */
export function PoiPanel({
  pois,
  maxPois,
  criterio,
  algoritmo,
  isCalculatingRoute,
  isRunningBenchmark,
  hasRouteResult,
  onChangeCriterio,
  onChangeAlgoritmo,
  onRemovePoi,
  onClearAll,
  onCalculateRoute,
  onRunBenchmark,
}: PoiPanelProps) {
  const allPoisResolved =
    pois.length >= 2 &&
    pois.every((poi) => poi.status === "resolved" && poi.vertice);
  const isBusy = isCalculatingRoute || isRunningBenchmark;
  const canCalculateRoute = allPoisResolved && !isBusy;
  const hasAnySelection = pois.length > 0 || hasRouteResult;
  const isLimitReached = pois.length >= maxPois;

  return (
    <section
      aria-label="Pontos de Interesse"
      className="w-full shrink-0 rounded-xl border border-slate-200/80 bg-white/95 p-4 text-slate-900 shadow-lg backdrop-blur-md"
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
              ? {
                  latitude: poi.vertice.latitude,
                  longitude: poi.vertice.longitude,
                }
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

      <div className="mt-3 space-y-2 border-t border-slate-200/70 pt-3">
        <SegmentedSelector
          label="Critério de otimização"
          ariaLabel="Critério de otimização"
          value={criterio}
          options={CRITERIO_OPTIONS}
          onChange={onChangeCriterio}
        />

        <SegmentedSelector
          label="Algoritmo"
          ariaLabel="Algoritmo de roteamento"
          value={algoritmo}
          options={ALGORITMO_OPTIONS}
          onChange={onChangeAlgoritmo}
        />
      </div>

      <div className="mt-3 space-y-2">
        <div className="flex items-center gap-2">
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

        <button
          type="button"
          onClick={onRunBenchmark}
          disabled={!canCalculateRoute}
          className="w-full cursor-pointer rounded-lg border border-indigo-200 bg-indigo-50 px-3 py-2 text-xs font-semibold text-indigo-700 transition-colors hover:bg-indigo-100 disabled:cursor-not-allowed disabled:border-slate-200 disabled:bg-slate-50 disabled:text-slate-400"
        >
          {isRunningBenchmark
            ? "Executando benchmark..."
            : "Comparar algoritmos (Benchmark)"}
        </button>
      </div>
    </section>
  );
}
