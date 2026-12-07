import type {
  AlgoritmoRota,
  InfoMapaDTO,
  ResultadoRota,
  TipoPeso,
} from "~/types/map";

export interface MetricsPanelProps {
  mapInfo: InfoMapaDTO | null;
  routeResult: ResultadoRota | null;
  isCalculatingRoute: boolean;
  isExpanded: boolean;
  onToggleExpanded: () => void;
}

function formatInteger(value: number): string {
  return Math.round(value).toLocaleString("pt-BR");
}

function formatDecimal(value: number, fractionDigits = 2): string {
  return value.toLocaleString("pt-BR", {
    minimumFractionDigits: fractionDigits,
    maximumFractionDigits: fractionDigits,
  });
}

function formatDistance(meters: number): string {
  if (meters < 1000) {
    return `${formatInteger(meters)} m`;
  }
  return `${formatDecimal(meters / 1000, 2)} km`;
}

function formatDuration(totalSeconds: number): string {
  const rounded = Math.round(totalSeconds);
  if (rounded < 60) {
    return `${rounded} s`;
  }
  const minutes = Math.floor(rounded / 60);
  const seconds = rounded % 60;
  return seconds === 0 ? `${minutes} min` : `${minutes} min ${seconds} s`;
}

function formatAlgorithmLabel(algoritmo: AlgoritmoRota): string {
  return algoritmo === "BellmanFord" ? "Bellman-Ford" : "Dijkstra";
}

function formatCriterionLabel(criterio: TipoPeso): string {
  return criterio === "Tempo" ? "Menor tempo" : "Menor distância";
}

function getCollapsedSummary(
  mapInfo: InfoMapaDTO | null,
  routeResult: ResultadoRota | null,
  isCalculatingRoute: boolean
): { text: string; toneClass: string } {
  if (isCalculatingRoute) {
    return {
      text: "Calculando...",
      toneClass: "bg-blue-50 text-blue-700 border-blue-200",
    };
  }
  if (routeResult && !routeResult.sucesso) {
    return {
      text: "Desconectado",
      toneClass: "bg-rose-50 text-rose-700 border-rose-200",
    };
  }
  if (routeResult?.sucesso) {
    return {
      text: `${formatDistance(routeResult.distanciaTotalMetros)} • ${formatDecimal(routeResult.metricas.tempoExecucaoMs, 2)} ms`,
      toneClass: "bg-emerald-50 text-emerald-700 border-emerald-200",
    };
  }
  if (mapInfo) {
    return {
      text: `${formatInteger(mapInfo.totalVertices)} vértices`,
      toneClass: "bg-slate-100 text-slate-600 border-slate-200",
    };
  }
  return {
    text: "Carregando...",
    toneClass: "bg-slate-100 text-slate-500 border-slate-200",
  };
}

/**
 * Collapsible panel placed below `PoiPanel` displaying graph metadata (`InfoMapaDTO`),
 * route summary (`RotaCalculadaDTO` / `RotaInvalidaDTO`), and benchmarking metrics
 * aligned with `docs/api/main.tsp` and Section 5.2 of `docs/15_etapa1_planejamento.md`.
 */
export function MetricsPanel({
  mapInfo,
  routeResult,
  isCalculatingRoute,
  isExpanded,
  onToggleExpanded,
}: MetricsPanelProps) {
  const summary = getCollapsedSummary(mapInfo, routeResult, isCalculatingRoute);

  return (
    <section
      aria-label="Informações e Métricas"
      className="w-full shrink-0 rounded-xl border border-slate-200/80 bg-white/95 text-slate-900 shadow-lg backdrop-blur-md">
      <button
        type="button"
        onClick={onToggleExpanded}
        aria-expanded={isExpanded}
        aria-controls="metrics-panel-content"
        className="flex w-full cursor-pointer items-center justify-between gap-2 rounded-xl px-4 py-3 text-left transition-colors hover:bg-slate-50/80">
        <div className="min-w-0 flex-1">
          <h2 className="text-sm font-semibold tracking-tight text-slate-900">
            Informações e Métricas
          </h2>
        </div>

        <span
          className={`shrink-0 rounded-full border px-2 py-0.5 text-[11px] font-medium ${summary.toneClass}`}>
          {summary.text}
        </span>

        <svg
          aria-hidden="true"
          viewBox="0 0 20 20"
          fill="currentColor"
          className={`h-4 w-4 shrink-0 text-slate-500 transition-transform duration-200 ${
            isExpanded ? "rotate-180" : ""
          }`}>
          <path
            fillRule="evenodd"
            d="M5.23 7.21a.75.75 0 011.06.02L10 11.168l3.71-3.938a.75.75 0 111.08 1.04l-4.25 4.5a.75.75 0 01-1.08 0l-4.25-4.5a.75.75 0 01.02-1.06z"
            clipRule="evenodd"
          />
        </svg>
      </button>

      {isExpanded && (
        <div
          id="metrics-panel-content"
          className="space-y-3 border-t border-slate-200/80 px-4 pt-3 pb-4">
          {/* Seção 1: InfoMapaDTO */}
          <div>
            <div className="mb-1.5 flex items-center justify-between">
              <h3 className="text-[11px] font-semibold tracking-wide text-slate-500 uppercase">
                Malha Viária
              </h3>
            </div>

            {mapInfo ? (
              <div className="space-y-1.5">
                <div className="grid grid-cols-2 gap-2">
                  <div className="rounded-lg border border-slate-200 bg-slate-50/70 px-2.5 py-2">
                    <p className="text-[11px] text-slate-500">Vértices</p>
                    <p className="font-mono text-xs font-semibold text-slate-800">
                      {formatInteger(mapInfo.totalVertices)}
                    </p>
                  </div>
                  <div className="rounded-lg border border-slate-200 bg-slate-50/70 px-2.5 py-2">
                    <p className="text-[11px] text-slate-500">Arestas</p>
                    <p className="font-mono text-xs font-semibold text-slate-800">
                      {formatInteger(mapInfo.totalArestas)}
                    </p>
                  </div>
                </div>
                <div className="rounded-lg border border-slate-200 bg-slate-50/70 px-2.5 py-1.5">
                  <p className="text-[10px] font-medium text-slate-500">
                    Bounding Box
                  </p>
                  <p className="mt-0.5 font-mono text-[10px] leading-relaxed text-slate-600">
                    Lat: {mapInfo.boundingBox.minLat.toFixed(4)} ..{" "}
                    {mapInfo.boundingBox.maxLat.toFixed(4)}
                    <br />
                    Lng: {mapInfo.boundingBox.minLong.toFixed(4)} ..{" "}
                    {mapInfo.boundingBox.maxLong.toFixed(4)}
                  </p>
                </div>
              </div>
            ) : (
              <p className="rounded-lg border border-dashed border-slate-200 bg-slate-50/80 px-3 py-2 text-xs text-slate-500">
                Carregando informações da malha viária...
              </p>
            )}
          </div>

          {/* Seção 2: Resumo da Rota */}
          <div>
            <div className="mb-1.5 flex items-center justify-between">
              <h3 className="text-[11px] font-semibold tracking-wide text-slate-500 uppercase">
                Resumo da Rota
              </h3>
            </div>

            {isCalculatingRoute ? (
              <div className="flex items-center gap-2 rounded-lg border border-blue-200 bg-blue-50/80 px-3 py-2.5 text-xs text-blue-800">
                <span className="inline-block h-2 w-2 animate-pulse rounded-full bg-blue-600" />
                Executando algoritmo de caminho mínimo...
              </div>
            ) : !routeResult ? (
              <p className="rounded-lg border border-dashed border-slate-200 bg-slate-50/80 px-3 py-2.5 text-xs leading-relaxed text-slate-600">
                Calcule uma rota entre 2 POIs para visualizar o resumo e as
                métricas do motor.
              </p>
            ) : !routeResult.sucesso ? (
              <div className="space-y-2 rounded-lg border border-rose-200 bg-rose-50/90 p-2.5 text-xs text-rose-900">
                <div className="flex flex-wrap items-center gap-1.5">
                  <span className="rounded-full bg-rose-600 px-2 py-0.5 text-[10px] font-semibold text-white">
                    Desconectado (400)
                  </span>
                  <span className="rounded-full bg-white/80 px-2 py-0.5 text-[10px] font-medium text-rose-800">
                    {formatAlgorithmLabel(routeResult.algoritmo)}
                  </span>
                  <span className="rounded-full bg-white/80 px-2 py-0.5 text-[10px] font-medium text-rose-800">
                    {formatCriterionLabel(routeResult.criterio)}
                  </span>
                </div>
                <p className="leading-relaxed text-rose-800">
                  {routeResult.mensagem}
                </p>
              </div>
            ) : (
              <div className="space-y-2">
                <div className="flex flex-wrap items-center gap-1.5">
                  <span className="rounded-full bg-emerald-100 px-2 py-0.5 text-[10px] font-semibold text-emerald-800">
                    Conectado
                  </span>
                  <span className="rounded-full bg-blue-100 px-2 py-0.5 text-[10px] font-medium text-blue-800">
                    {formatAlgorithmLabel(routeResult.algoritmo)}
                  </span>
                  <span className="rounded-full bg-slate-100 px-2 py-0.5 text-[10px] font-medium text-slate-700">
                    {formatCriterionLabel(routeResult.criterio)}
                  </span>
                </div>

                <div className="grid grid-cols-2 gap-2">
                  <div className="rounded-lg border border-blue-200 bg-blue-50/80 px-2.5 py-2">
                    <p className="text-[11px] text-blue-700">Distância total</p>
                    <p className="font-mono text-xs font-semibold text-blue-950">
                      {formatDistance(routeResult.distanciaTotalMetros)}
                    </p>
                  </div>
                  <div
                    className="rounded-lg border border-blue-200 bg-blue-50/80 px-2.5 py-2"
                    title="Tempo teórico estimado com base na extensão dos trechos e limites de velocidade da via (modelo estático).">
                    <p className="text-[11px] text-blue-700">Tempo teórico</p>
                    <p className="font-mono text-xs font-semibold text-blue-950">
                      {formatDuration(routeResult.tempoTotalSegundos)}
                    </p>
                  </div>
                </div>
              </div>
            )}
          </div>

          {/* Seção 3: Métricas do Motor (MetricasDTO + Seção 5.2) */}
          {routeResult?.sucesso && !isCalculatingRoute && (
            <div>
              <div className="mb-1.5 flex items-center justify-between">
                {/* MetricasDTO */}
                <h3 className="text-[11px] font-semibold tracking-wide text-slate-500 uppercase">
                  Métricas de Benchmarking
                </h3>
              </div>

              <div className="grid grid-cols-2 gap-2">
                <div
                  className="rounded-lg border border-slate-200 bg-slate-50/70 px-2.5 py-2"
                  title="Medido com Stopwatch apenas no MotorAlgoritmos (exclui ChunkLoader, HTTP e renderização no Leaflet).">
                  <p className="text-[11px] text-slate-500">Tempo algoritmo</p>
                  <p className="font-mono text-xs font-semibold text-slate-900">
                    {formatDecimal(routeResult.metricas.tempoExecucaoMs, 2)} ms
                  </p>
                  <p className="text-[10px] text-slate-400">Stopwatch motor</p>
                </div>

                <div
                  className="rounded-lg border border-slate-200 bg-slate-50/70 px-2.5 py-2"
                  title="Estimativa de alocação gerenciada obtida por GC.GetAllocatedBytesForCurrentThread().">
                  <p className="text-[11px] text-slate-500">Memória (est.)</p>
                  <p className="font-mono text-xs font-semibold text-slate-900">
                    {formatDecimal(routeResult.metricas.memoriaEstimadaKB, 1)}{" "}
                    KB
                  </p>
                  <p className="text-[10px] text-slate-400">Alocação GC est.</p>
                </div>

                <div
                  className="rounded-lg border border-slate-200 bg-slate-50/70 px-2.5 py-2"
                  title="Quantidade de vértices efetivamente processados durante a execução do algoritmo.">
                  <p className="text-[11px] text-slate-500">
                    Vértices visitados
                  </p>
                  <p className="font-mono text-xs font-semibold text-slate-900">
                    {formatInteger(routeResult.metricas.verticesVisitados)}
                  </p>
                </div>

                <div
                  className="rounded-lg border border-slate-200 bg-slate-50/70 px-2.5 py-2"
                  title="Quantidade de exames de arestas realizados (uma mesma aresta pode ser examinada mais de uma vez).">
                  <p className="text-[11px] text-slate-500">
                    Arestas exploradas
                  </p>
                  <p className="font-mono text-xs font-semibold text-slate-900">
                    {formatInteger(routeResult.metricas.arestasExploradas)}
                  </p>
                </div>
              </div>

              {(routeResult.metricas.relaxamentosBemSucedidos !== undefined ||
                routeResult.metricas.tempoTotalRequisicaoMs !== undefined) && (
                <div className="mt-2 space-y-1 rounded-lg border border-slate-200/80 bg-slate-50/50 px-2.5 py-2 text-[11px]">
                  {routeResult.metricas.relaxamentosBemSucedidos !==
                    undefined && (
                    <div
                      className="flex items-center justify-between gap-2"
                      title="Contador complementar (Seção 5.2): quantidade de vezes em que uma estimativa de custo foi reduzida.">
                      <span className="text-slate-600">
                        Relaxamentos bem-sucedidos
                      </span>
                      <span className="font-mono font-semibold text-slate-800">
                        {formatInteger(
                          routeResult.metricas.relaxamentosBemSucedidos
                        )}
                      </span>
                    </div>
                  )}
                  {routeResult.metricas.tempoTotalRequisicaoMs !==
                    undefined && (
                    <div
                      className="flex items-center justify-between gap-2"
                      title="Tempo total percebido da requisição (separado de tempoExecucaoMs conforme Seção 5.2).">
                      <span className="text-slate-600">
                        Tempo total requisição
                      </span>
                      <span className="font-mono font-semibold text-slate-800">
                        {formatDecimal(
                          routeResult.metricas.tempoTotalRequisicaoMs,
                          2
                        )}{" "}
                        ms
                      </span>
                    </div>
                  )}
                </div>
              )}

              <p className="mt-2 text-[10px] leading-relaxed text-slate-500">
                Metodologia 5.2: o tempo do algoritmo isola apenas o{" "}
                <span className="font-mono">MotorAlgoritmos</span> via{" "}
                <span className="font-mono">Stopwatch</span>; memória é
                estimativa de alocação gerenciada e exames de aresta podem
                revisitar arestas.
              </p>
            </div>
          )}
        </div>
      )}
    </section>
  );
}
