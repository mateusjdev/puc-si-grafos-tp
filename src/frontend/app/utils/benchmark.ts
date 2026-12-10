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
    melhorCaso: "O(V)",
    casoMedio: "O(V√V + E)",
    piorCaso: "O(V² + E)",
    complexidadeEspaco: "O(V)",
    notaImplementacao:
      "Formulação do corte com atualização incremental sem fila de prioridade (heap): examina cada aresta uma única vez e percorre apenas a fronteira ativa (~√V em mapas 2D), com parada antecipada ao alcançar o destino.",
  },
  BellmanFord: {
    algoritmo: "BellmanFord",
    nome: "Bellman-Ford",
    melhorCaso: "O(V + E)",
    casoMedio: "O(k · E)",
    piorCaso: "O(V · E)",
    complexidadeEspaco: "O(V + E)",
    notaImplementacao:
      "Relaxamento global de todas as arestas em até V−1 passagens (k passagens até estabilizar, onde k ≈ √V em mapas 2D), sem parada por destino e com passagem extra para verificar ciclos negativos.",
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
