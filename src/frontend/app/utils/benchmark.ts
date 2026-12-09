import type {
  AlgoritmoComplexidade,
  AlgoritmoRota,
  TipoPeso,
} from "~/types/map";

export const ALGORITMOS_DISPONIVEIS: readonly AlgoritmoRota[] = [
  "Dijkstra",
  "BellmanFord",
] as const;

export const COMPLEXIDADE_ALGORITMOS: Record<
  AlgoritmoRota,
  AlgoritmoComplexidade
> = {
  Dijkstra: {
    algoritmo: "Dijkstra",
    nome: "Dijkstra",
    complexidadeTempo: "O(V · (V + E))",
    complexidadeEspaco: "O(V)",
    notaImplementacao:
      "Formulação do corte sem fila de prioridade (heap): a cada iteração varre os vértices já resolvidos e suas arestas de saída; possui parada antecipada ao alcançar o destino.",
  },
  BellmanFord: {
    algoritmo: "BellmanFord",
    nome: "Bellman-Ford",
    complexidadeTempo: "O(V · E)",
    complexidadeEspaco: "O(V + E)",
    notaImplementacao:
      "Relaxamento global de todas as arestas em até V−1 passagens, com parada antecipada quando uma passagem não altera distâncias e verificação final de ciclo negativo.",
  },
};

export function formatInteger(value: number): string {
  return Math.round(value).toLocaleString("pt-BR");
}

export function formatDecimal(value: number, fractionDigits = 2): string {
  return value.toLocaleString("pt-BR", {
    minimumFractionDigits: fractionDigits,
    maximumFractionDigits: fractionDigits,
  });
}

export function formatDistance(meters: number): string {
  if (meters < 1000) {
    return `${formatInteger(meters)} m`;
  }
  return `${formatDecimal(meters / 1000, 2)} km`;
}

export function formatDuration(totalSeconds: number): string {
  const rounded = Math.round(totalSeconds);
  if (rounded < 60) {
    return `${rounded} s`;
  }
  const minutes = Math.floor(rounded / 60);
  const seconds = rounded % 60;
  return seconds === 0 ? `${minutes} min` : `${minutes} min ${seconds} s`;
}

export function formatAlgorithmLabel(algoritmo: AlgoritmoRota): string {
  return COMPLEXIDADE_ALGORITMOS[algoritmo].nome;
}

export function formatCriterionLabel(criterio: TipoPeso): string {
  return criterio === "Tempo" ? "Menor tempo" : "Menor distância";
}
