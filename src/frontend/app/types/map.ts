export interface Coordenadas {
  latitude: number;
  longitude: number;
}

export interface Vertice {
  id: number;
  latitude: number;
  longitude: number;
  nomeRua?: string;
}

export type PoiStatus = "resolving" | "resolved";

export interface PoiItem {
  localId: string;
  clickedCoordinates: Coordenadas;
  status: PoiStatus;
  vertice?: Vertice;
}

export type TipoPeso = "Distancia" | "Tempo";

export type AlgoritmoRota = "Dijkstra" | "BellmanFord";

export interface BoundingBox {
  minLat: number;
  maxLat: number;
  minLong: number;
  maxLong: number;
}

export interface InfoMapaDTO {
  totalVertices: number;
  totalArestas: number;
  boundingBox: BoundingBox;
}

export interface VerticeMalhaDTO {
  id: number;
  latitude: number;
  longitude: number;
}

export interface ArestaMalhaDTO {
  origemId: number;
  destinoId: number;
}

export interface MalhaCarregadaDTO {
  totalVertices: number;
  totalArestas: number;
  vertices: VerticeMalhaDTO[];
  arestas: ArestaMalhaDTO[];
}

export interface MetricasDTO {
  tempoExecucaoMs: number;
  verticesVisitados: number;
  arestasExploradas: number;
  memoriaEstimadaKB: number;
  /** Contador complementar recomendado na Seção 5.2 (fora do contrato mínimo). */
  relaxamentosBemSucedidos?: number;
  /** Vértices considerados nas passagens do Bellman-Ford (Seção 5.2). */
  verticesConsideradosPassagens?: number;
  /** Variação aproximada do heap gerenciado via GC.GetTotalMemory(false) (Seção 5.2). */
  variacaoHeapKB?: number;
  /** Tempo total da requisição medido separadamente no controller (Seção 5.2). */
  tempoTotalRequisicaoMs?: number;
  /** Algoritmo de verificação prévia de alcançabilidade (BFS/DFS, Seção 5.4). */
  conectividadeAlgoritmo?: "BFS" | "DFS";
}

export interface CalcularRotaRequestDTO {
  verticeIds?: number[];
  pontos?: Coordenadas[];
  criterio?: TipoPeso;
  algoritmo?: AlgoritmoRota;
  retornarAOrigem?: boolean;
}

export interface RotaCalculadaDTO {
  sucesso: true;
  conectado: true;
  distanciaTotalMetros: number;
  tempoTotalSegundos: number;
  caminho: Coordenadas[];
  ordemVertices?: number[];
  metricas: MetricasDTO;
  algoritmo: AlgoritmoRota;
  criterio: TipoPeso;
}

export interface RotaInvalidaDTO {
  sucesso: false;
  conectado: false;
  mensagem: string;
  algoritmo: AlgoritmoRota;
  criterio: TipoPeso;
}

export type ResultadoRota = RotaCalculadaDTO | RotaInvalidaDTO;

export interface AlgoritmoComplexidade {
  algoritmo: AlgoritmoRota;
  nome: string;
  melhorCaso: string;
  casoMedio: string;
  piorCaso: string;
  complexidadeEspaco: string;
  notaImplementacao: string;
}

export type BenchmarkAlgoritmoStatus = "pending" | "running" | "done";

export interface BenchmarkAlgoritmoEntry {
  algoritmo: AlgoritmoRota;
  status: BenchmarkAlgoritmoStatus;
  resultado?: ResultadoRota;
}

export interface BenchmarkRun {
  criterio: TipoPeso;
  origem: Vertice;
  destino: Vertice;
  entries: BenchmarkAlgoritmoEntry[];
  isRunning: boolean;
  startedAt: number;
  finishedAt?: number;
}
