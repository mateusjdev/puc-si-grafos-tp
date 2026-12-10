import { useEffect } from "react";
import type {
  AlgoritmoRota,
  BenchmarkAlgoritmoEntry,
  BenchmarkRun,
  RotaCalculadaDTO,
  Vertice,
} from "~/types/map";
import {
  COMPLEXIDADE_ALGORITMOS,
  formatAlgorithmLabel,
  formatCriterionLabel,
  formatDecimal,
  formatDistance,
  formatDuration,
  formatInteger,
} from "~/utils/benchmark";

export interface BenchmarkModalProps {
  benchmarkRun: BenchmarkRun;
  onClose: () => void;
  onRerun: () => void;
}

function formatVerticeLabel(vertice: Vertice): string {
  if (vertice.nomeRua && vertice.nomeRua.trim().length > 0) {
    return `${vertice.nomeRua} (#${vertice.id})`;
  }
  return `Vértice #${vertice.id}`;
}

function getSuccessfulResult(
  entry: BenchmarkAlgoritmoEntry,
): RotaCalculadaDTO | null {
  if (entry.status === "done" && entry.resultado?.sucesso) {
    return entry.resultado;
  }
  return null;
}

function getBestAlgorithmForLowerMetric(
  entries: BenchmarkAlgoritmoEntry[],
  extractor: (result: RotaCalculadaDTO) => number | undefined,
): AlgoritmoRota | null {
  let bestAlg: AlgoritmoRota | null = null;
  let bestVal = Number.POSITIVE_INFINITY;
  let validCount = 0;

  for (const entry of entries) {
    const res = getSuccessfulResult(entry);
    if (!res) continue;
    const val = extractor(res);
    if (typeof val !== "number" || Number.isNaN(val)) continue;
    validCount += 1;
    if (val < bestVal) {
      bestVal = val;
      bestAlg = entry.algoritmo;
    }
  }

  if (validCount < 2) {
    return null;
  }

  // If all valid entries are tied at the minimum, do not highlight a single winner.
  let tieCount = 0;
  for (const entry of entries) {
    const res = getSuccessfulResult(entry);
    if (!res) continue;
    const val = extractor(res);
    if (val === bestVal) {
      tieCount += 1;
    }
  }

  return tieCount === 1 ? bestAlg : null;
}

function getSpeedupSummary(entries: BenchmarkAlgoritmoEntry[]): string | null {
  const timed = entries
    .map((entry) => {
      const res = getSuccessfulResult(entry);
      return res
        ? {
            algoritmo: entry.algoritmo,
            ms: res.metricas.tempoExecucaoMs,
          }
        : null;
    })
    .filter(
      (item): item is { algoritmo: AlgoritmoRota; ms: number } =>
        item !== null && item.ms > 0,
    );

  if (timed.length < 2) {
    return null;
  }

  const sorted = [...timed].sort((a, b) => a.ms - b.ms);
  const fastest = sorted[0];
  const slowest = sorted[sorted.length - 1];
  const ratio = slowest.ms / fastest.ms;

  if (!Number.isFinite(ratio) || ratio < 1.01) {
    return null;
  }

  return `${formatAlgorithmLabel(fastest.algoritmo)} foi ${formatDecimal(ratio, 2)}× mais rápido que ${formatAlgorithmLabel(slowest.algoritmo)}`;
}

interface MetricRowConfig {
  id: string;
  label: string;
  description?: string;
  alwaysShow?: boolean;
  lowerIsBetter?: boolean;
  getNumericValue?: (result: RotaCalculadaDTO) => number | undefined;
  renderValue: (result: RotaCalculadaDTO) => string | null;
}

const METRIC_ROWS: MetricRowConfig[] = [
  {
    id: "distanciaTotalMetros",
    label: "Distância total",
    alwaysShow: true,
    renderValue: (r) => formatDistance(r.distanciaTotalMetros),
  },
  {
    id: "tempoTotalSegundos",
    label: "Tempo teórico",
    description:
      "Tempo estimado com base na extensão dos trechos e limites de velocidade.",
    alwaysShow: true,
    renderValue: (r) => formatDuration(r.tempoTotalSegundos),
  },
  {
    id: "tempoExecucaoMs",
    label: "Tempo do algoritmo",
    description: "Medido com Stopwatch exclusivamente no motor de algoritmos.",
    alwaysShow: true,
    lowerIsBetter: true,
    getNumericValue: (r) => r.metricas.tempoExecucaoMs,
    renderValue: (r) => `${formatDecimal(r.metricas.tempoExecucaoMs, 2)} ms`,
  },
  {
    id: "tempoTotalRequisicaoMs",
    label: "Tempo total da requisição",
    description: "Tempo total medido no controller incluindo overhead da API.",
    lowerIsBetter: true,
    getNumericValue: (r) => r.metricas.tempoTotalRequisicaoMs,
    renderValue: (r) =>
      r.metricas.tempoTotalRequisicaoMs !== undefined
        ? `${formatDecimal(r.metricas.tempoTotalRequisicaoMs, 2)} ms`
        : null,
  },
  {
    id: "memoriaEstimadaKB",
    label: "Memória estimada",
    description:
      "Alocação gerenciada obtida via GC.GetAllocatedBytesForCurrentThread().",
    alwaysShow: true,
    lowerIsBetter: true,
    getNumericValue: (r) => r.metricas.memoriaEstimadaKB,
    renderValue: (r) => `${formatDecimal(r.metricas.memoriaEstimadaKB, 1)} KB`,
  },
  {
    id: "verticesVisitados",
    label: "Vértices visitados",
    description: "Quantidade de vértices efetivamente processados.",
    alwaysShow: true,
    lowerIsBetter: true,
    getNumericValue: (r) => r.metricas.verticesVisitados,
    renderValue: (r) => formatInteger(r.metricas.verticesVisitados),
  },
  {
    id: "arestasExploradas",
    label: "Arestas exploradas",
    description:
      "Total de exames de arestas (uma mesma aresta pode ser examinada múltiplas vezes).",
    alwaysShow: true,
    lowerIsBetter: true,
    getNumericValue: (r) => r.metricas.arestasExploradas,
    renderValue: (r) => formatInteger(r.metricas.arestasExploradas),
  },
  {
    id: "relaxamentosBemSucedidos",
    label: "Relaxamentos bem-sucedidos",
    description:
      "Quantidade de vezes em que uma estimativa de custo foi reduzida.",
    lowerIsBetter: true,
    getNumericValue: (r) => r.metricas.relaxamentosBemSucedidos,
    renderValue: (r) =>
      r.metricas.relaxamentosBemSucedidos !== undefined
        ? formatInteger(r.metricas.relaxamentosBemSucedidos)
        : null,
  },
  {
    id: "verticesConsideradosPassagens",
    label: "Vértices nas passagens",
    description: "Vértices considerados nas passagens do algoritmo.",
    lowerIsBetter: true,
    getNumericValue: (r) => r.metricas.verticesConsideradosPassagens,
    renderValue: (r) =>
      r.metricas.verticesConsideradosPassagens !== undefined
        ? formatInteger(r.metricas.verticesConsideradosPassagens)
        : null,
  },
  {
    id: "variacaoHeapKB",
    label: "Variação do heap",
    description: "Variação aproximada do heap gerenciado via GC.GetTotalMemory.",
    lowerIsBetter: true,
    getNumericValue: (r) => r.metricas.variacaoHeapKB,
    renderValue: (r) =>
      r.metricas.variacaoHeapKB !== undefined
        ? `${formatDecimal(r.metricas.variacaoHeapKB, 1)} KB`
        : null,
  },
  {
    id: "conectividadeAlgoritmo",
    label: "Verificação de conectividade",
    description: "Algoritmo usado para checagem prévia de alcançabilidade.",
    renderValue: (r) => r.metricas.conectividadeAlgoritmo ?? null,
  },
];

export function BenchmarkModal({
  benchmarkRun,
  onClose,
  onRerun,
}: BenchmarkModalProps) {
  useEffect(() => {
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") {
        onClose();
      }
    };
    window.addEventListener("keydown", handleKeyDown);
    return () => {
      window.removeEventListener("keydown", handleKeyDown);
    };
  }, [onClose]);

  const { entries, criterio, origem, destino, isRunning } = benchmarkRun;
  const runningIndex = entries.findIndex((entry) => entry.status === "running");
  const completedCount = entries.filter((entry) => entry.status === "done").length;
  const speedupSummary = !isRunning ? getSpeedupSummary(entries) : null;

  const visibleRows = METRIC_ROWS.filter((row) => {
    if (row.alwaysShow) return true;
    return entries.some((entry) => {
      const res = getSuccessfulResult(entry);
      return res !== null && row.renderValue(res) !== null;
    });
  });

  return (
    <div
      className="fixed inset-0 z-[1200] flex items-center justify-center bg-slate-950/50 p-3 backdrop-blur-xs sm:p-6"
      role="presentation"
      onClick={(event) => {
        if (event.target === event.currentTarget) {
          onClose();
        }
      }}
    >
      <section
        role="dialog"
        aria-modal="true"
        aria-labelledby="benchmark-modal-title"
        className="flex max-h-[90dvh] w-full max-w-3xl flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white text-slate-900 shadow-2xl"
      >
        {/* Header */}
        <header className="flex items-start justify-between gap-3 border-b border-slate-200 px-5 py-4">
          <div className="min-w-0 space-y-1">
            <div className="flex flex-wrap items-center gap-2">
              <h2
                id="benchmark-modal-title"
                className="text-base font-semibold tracking-tight text-slate-900"
              >
                Benchmark de Algoritmos
              </h2>
              <span className="rounded-full bg-slate-100 px-2.5 py-0.5 text-[11px] font-medium text-slate-700">
                {formatCriterionLabel(criterio)}
              </span>
            </div>
            <p className="truncate text-xs text-slate-500">
              {formatVerticeLabel(origem)} → {formatVerticeLabel(destino)}
            </p>
          </div>

          <button
            type="button"
            onClick={onClose}
            aria-label="Fechar benchmark"
            className="cursor-pointer rounded-lg p-1.5 text-slate-400 transition-colors hover:bg-slate-100 hover:text-slate-700"
          >
            <svg
              aria-hidden="true"
              viewBox="0 0 20 20"
              fill="currentColor"
              className="h-5 w-5"
            >
              <path d="M6.28 5.22a.75.75 0 00-1.06 1.06L8.94 10l-3.72 3.72a.75.75 0 101.06 1.06L10 11.06l3.72 3.72a.75.75 0 101.06-1.06L11.06 10l3.72-3.72a.75.75 0 00-1.06-1.06L10 8.94 6.28 5.22z" />
            </svg>
          </button>
        </header>

        {/* Body */}
        <div className="flex-1 space-y-5 overflow-y-auto px-5 py-4">
          {/* Progress / Speedup banner */}
          {isRunning ? (
            <div className="flex items-center justify-between gap-3 rounded-xl border border-blue-200 bg-blue-50/80 px-3.5 py-2.5 text-xs text-blue-900">
              <div className="flex items-center gap-2.5">
                <span className="inline-block h-2.5 w-2.5 animate-pulse rounded-full bg-blue-600" />
                <span className="font-medium">
                  {runningIndex >= 0
                    ? `Executando ${runningIndex + 1}/${entries.length}: ${formatAlgorithmLabel(entries[runningIndex].algoritmo)}...`
                    : "Preparando execução sequencial..."}
                </span>
              </div>
              <span className="font-mono text-[11px] text-blue-700">
                {completedCount}/{entries.length} concluídos
              </span>
            </div>
          ) : (
            speedupSummary && (
              <div className="flex items-center gap-2 rounded-xl border border-emerald-200 bg-emerald-50/80 px-3.5 py-2.5 text-xs font-medium text-emerald-900">
                <span className="inline-block h-2 w-2 rounded-full bg-emerald-500" />
                <span>{speedupSummary}</span>
              </div>
            )
          )}

          {/* Complexity cards */}
          <div>
            <h3 className="mb-2 text-[11px] font-semibold tracking-wide text-slate-500 uppercase">
              Complexidade na Versão Implementada
            </h3>
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              {entries.map((entry) => {
                const info = COMPLEXIDADE_ALGORITMOS[entry.algoritmo];
                return (
                  <div
                    key={entry.algoritmo}
                    className="rounded-xl border border-slate-200 bg-slate-50/70 p-3.5"
                  >
                    <div className="mb-2 flex items-center justify-between gap-2">
                      <span className="text-sm font-semibold text-slate-900">
                        {info.nome}
                      </span>
                      <span
                        className={`rounded-full px-2 py-0.5 text-[10px] font-semibold ${
                          entry.status === "running"
                            ? "bg-blue-100 text-blue-700"
                            : entry.status === "done"
                              ? entry.resultado?.sucesso
                                ? "bg-emerald-100 text-emerald-700"
                                : "bg-rose-100 text-rose-700"
                              : "bg-slate-200 text-slate-600"
                        }`}
                      >
                        {entry.status === "running"
                          ? "Executando..."
                          : entry.status === "pending"
                            ? "Na fila"
                            : entry.resultado?.sucesso
                              ? "Conectado"
                              : "Desconectado"}
                      </span>
                    </div>

                    <div className="mb-2.5 grid grid-cols-2 gap-1.5">
                      <span className="rounded-md border border-emerald-200 bg-emerald-50 px-2 py-0.5 font-mono text-[11px] font-semibold text-emerald-900">
                        Melhor: {info.melhorCaso}
                      </span>
                      <span className="rounded-md border border-indigo-200 bg-indigo-50 px-2 py-0.5 font-mono text-[11px] font-semibold text-indigo-900">
                        Médio: {info.casoMedio}
                      </span>
                      <span className="rounded-md border border-amber-200 bg-amber-50 px-2 py-0.5 font-mono text-[11px] font-semibold text-amber-900">
                        Pior: {info.piorCaso}
                      </span>
                      <span className="rounded-md border border-slate-200 bg-white px-2 py-0.5 font-mono text-[11px] font-semibold text-slate-700">
                        Espaço: {info.complexidadeEspaco}
                      </span>
                    </div>

                    <p className="text-[11px] leading-relaxed text-slate-600">
                      {info.notaImplementacao}
                    </p>
                  </div>
                );
              })}
            </div>
          </div>

          {/* Side-by-side metrics table */}
          <div>
            <h3 className="mb-2 text-[11px] font-semibold tracking-wide text-slate-500 uppercase">
              Comparação de Métricas Registradas
            </h3>

            <div className="overflow-x-auto rounded-xl border border-slate-200">
              <table className="w-full border-collapse text-left text-xs">
                <thead>
                  <tr className="border-b border-slate-200 bg-slate-50 text-slate-600">
                    <th className="px-3.5 py-2.5 font-semibold">Métrica</th>
                    {entries.map((entry) => (
                      <th
                        key={entry.algoritmo}
                        className="px-3.5 py-2.5 font-semibold text-slate-900"
                      >
                        {formatAlgorithmLabel(entry.algoritmo)}
                      </th>
                    ))}
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {visibleRows.map((row) => {
                    const bestAlg =
                      row.lowerIsBetter && row.getNumericValue
                        ? getBestAlgorithmForLowerMetric(
                            entries,
                            row.getNumericValue,
                          )
                        : null;

                    return (
                      <tr
                        key={row.id}
                        className="transition-colors hover:bg-slate-50/70"
                      >
                        <td
                          className="px-3.5 py-2.5 font-medium text-slate-700"
                          title={row.description}
                        >
                          {row.label}
                        </td>
                        {entries.map((entry) => {
                          if (entry.status === "pending") {
                            return (
                              <td
                                key={entry.algoritmo}
                                className="px-3.5 py-2.5 text-slate-400"
                              >
                                Aguardando...
                              </td>
                            );
                          }
                          if (entry.status === "running") {
                            return (
                              <td
                                key={entry.algoritmo}
                                className="px-3.5 py-2.5 text-blue-600"
                              >
                                Calculando...
                              </td>
                            );
                          }

                          const res = getSuccessfulResult(entry);
                          if (!res) {
                            return (
                              <td
                                key={entry.algoritmo}
                                className="px-3.5 py-2.5 text-rose-600"
                              >
                                —
                              </td>
                            );
                          }

                          const formatted = row.renderValue(res);
                          const isBest = bestAlg === entry.algoritmo;

                          return (
                            <td
                              key={entry.algoritmo}
                              className={`px-3.5 py-2.5 font-mono ${
                                isBest
                                  ? "bg-emerald-50/60 font-semibold text-emerald-800"
                                  : "text-slate-900"
                              }`}
                            >
                              <div className="flex items-center gap-1.5">
                                <span>{formatted ?? "—"}</span>
                                {isBest && (
                                  <span className="rounded bg-emerald-100 px-1.5 py-0.5 font-sans text-[10px] font-semibold text-emerald-700">
                                    Melhor
                                  </span>
                                )}
                              </div>
                            </td>
                          );
                        })}
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>

            {/* Show error messages if any algorithm returned RotaInvalidaDTO */}
            {entries.some(
              (entry) =>
                entry.status === "done" &&
                entry.resultado &&
                !entry.resultado.sucesso,
            ) && (
              <div className="mt-3 space-y-1.5">
                {entries.map((entry) => {
                  if (
                    entry.status !== "done" ||
                    !entry.resultado ||
                    entry.resultado.sucesso
                  ) {
                    return null;
                  }
                  return (
                    <div
                      key={entry.algoritmo}
                      className="rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-xs text-rose-800"
                    >
                      <span className="font-semibold">
                        {formatAlgorithmLabel(entry.algoritmo)}:
                      </span>{" "}
                      {entry.resultado.mensagem}
                    </div>
                  );
                })}
              </div>
            )}
          </div>
        </div>

        {/* Footer */}
        <footer className="flex items-center justify-end gap-2 border-t border-slate-200 bg-slate-50/80 px-5 py-3">
          <button
            type="button"
            disabled={isRunning}
            onClick={onRerun}
            className="cursor-pointer rounded-lg border border-slate-300 bg-white px-3.5 py-1.5 text-xs font-semibold text-slate-700 transition-colors hover:bg-slate-100 disabled:cursor-not-allowed disabled:opacity-50"
          >
            {isRunning ? "Executando..." : "Executar novamente"}
          </button>
          <button
            type="button"
            onClick={onClose}
            className="cursor-pointer rounded-lg bg-slate-900 px-3.5 py-1.5 text-xs font-semibold text-white transition-colors hover:bg-slate-800"
          >
            Fechar
          </button>
        </footer>
      </section>
    </div>
  );
}
