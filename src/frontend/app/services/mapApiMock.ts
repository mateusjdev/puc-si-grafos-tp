import type {
  AlgoritmoRota,
  BoundingBox,
  Coordenadas,
  InfoMapaDTO,
  MetricasDTO,
  ResultadoRota,
  TipoPeso,
  Vertice,
} from "~/types/map";

const MOCK_MAP_INFO_DELAY_MS = 180;
const MOCK_VERTEX_DELAY_MS = 700;
const MOCK_ROUTE_DELAY_MS = 250;

const MOCK_BH_BOUNDING_BOX: BoundingBox = {
  minLat: -20.015,
  maxLat: -19.81,
  minLong: -44.045,
  maxLong: -43.86,
};

const MOCK_BASE_VERTICES = 48520;
const MOCK_BASE_ARESTAS = 112340;

const MOCK_STREETS: Array<string | undefined> = [
  "Av. Afonso Pena",
  "Av. Amazonas",
  "Rua da Bahia",
  "Av. do Contorno",
  undefined,
  "Av. Álvares Cabral",
  "Rua Pernambuco",
  undefined,
];

let nextMockVertexId = 1000;

function sleep(ms: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

function isWithinBoundingBox(coord: Coordenadas, bbox: BoundingBox): boolean {
  return (
    coord.latitude >= bbox.minLat &&
    coord.latitude <= bbox.maxLat &&
    coord.longitude >= bbox.minLong &&
    coord.longitude <= bbox.maxLong
  );
}

/**
 * Computes straight-line geographic distance in meters using the Haversine formula.
 */
export function calcularDistanciaHaversineMetros(
  origem: Coordenadas,
  destino: Coordenadas,
): number {
  const EARTH_RADIUS_M = 6_371_000;
  const toRad = (deg: number) => (deg * Math.PI) / 180;

  const dLat = toRad(destino.latitude - origem.latitude);
  const dLng = toRad(destino.longitude - origem.longitude);
  const lat1 = toRad(origem.latitude);
  const lat2 = toRad(destino.latitude);

  const a =
    Math.sin(dLat / 2) ** 2 +
    Math.cos(lat1) * Math.cos(lat2) * Math.sin(dLng / 2) ** 2;

  return 2 * EARTH_RADIUS_M * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));
}

function gerarCaminhoSimulado(
  origem: Coordenadas,
  destino: Coordenadas,
  criterio: TipoPeso,
): Coordenadas[] {
  const distanciaDireta = calcularDistanciaHaversineMetros(origem, destino);
  if (distanciaDireta < 40) {
    return [origem, destino];
  }

  const dLat = destino.latitude - origem.latitude;
  const dLng = destino.longitude - origem.longitude;
  const perpLat = -dLng;
  const perpLng = dLat;

  // "Tempo" simulates detouring onto faster arterial avenues; "Distancia" stays closer to direct geometry.
  const offsets =
    criterio === "Tempo"
      ? [
          { t: 0.18, s: 0.14 },
          { t: 0.42, s: 0.24 },
          { t: 0.68, s: 0.22 },
          { t: 0.88, s: 0.1 },
        ]
      : [
          { t: 0.22, s: -0.05 },
          { t: 0.5, s: 0.06 },
          { t: 0.78, s: -0.04 },
        ];

  const intermediarios: Coordenadas[] = offsets.map(({ t, s }) => ({
    latitude: origem.latitude + dLat * t + perpLat * s,
    longitude: origem.longitude + dLng * t + perpLng * s,
  }));

  return [origem, ...intermediarios, destino];
}

function calcularComprimentoCaminhoMetros(caminho: Coordenadas[]): number {
  let total = 0;
  for (let i = 1; i < caminho.length; i++) {
    total += calcularDistanciaHaversineMetros(caminho[i - 1], caminho[i]);
  }
  return total;
}

function gerarMetricasBenchmarkMock(
  distanciaMetros: number,
  algoritmo: AlgoritmoRota,
  criterio: TipoPeso,
  tempoTotalRequisicaoMs: number,
): MetricasDTO {
  const fatorEscala = Math.max(1, Math.round(distanciaMetros / 180));
  const jitter = 0.94 + Math.random() * 0.12;
  const criterioMultiplier = criterio === "Tempo" ? 1.06 : 1.0;
  const isBellmanFord = algoritmo === "BellmanFord";

  if (isBellmanFord) {
    const passagens = Math.min(18, 4 + Math.floor(fatorEscala / 3));
    const verticesUnicos = Math.min(
      MOCK_BASE_VERTICES,
      950 + fatorEscala * 240,
    );
    const verticesConsideradosPassagens = verticesUnicos * passagens;
    const arestasExploradas = MOCK_BASE_ARESTAS * passagens;
    const relaxamentosBemSucedidos = Math.round(verticesUnicos * 1.65);

    return {
      tempoExecucaoMs: Number(
        ((48.5 + fatorEscala * 6.4) * criterioMultiplier * jitter).toFixed(2),
      ),
      verticesVisitados: verticesUnicos,
      verticesConsideradosPassagens,
      arestasExploradas,
      memoriaEstimadaKB: Number(
        ((780 + verticesUnicos * 0.14) * jitter).toFixed(1),
      ),
      variacaoHeapKB: Number(
        ((420 + verticesUnicos * 0.08) * jitter).toFixed(1),
      ),
      relaxamentosBemSucedidos,
      tempoTotalRequisicaoMs,
      conectividadeAlgoritmo: "BFS",
    };
  }

  const verticesVisitados = Math.min(
    MOCK_BASE_VERTICES,
    Math.round((180 + fatorEscala * 42) * criterioMultiplier),
  );
  const arestasExploradas = Math.round(verticesVisitados * 2.35);
  const relaxamentosBemSucedidos = Math.round(verticesVisitados * 0.85);

  return {
    tempoExecucaoMs: Number(
      ((2.4 + fatorEscala * 0.45) * criterioMultiplier * jitter).toFixed(2),
    ),
    verticesVisitados,
    arestasExploradas,
    memoriaEstimadaKB: Number(
      ((240 + verticesVisitados * 0.09) * jitter).toFixed(1),
    ),
    variacaoHeapKB: Number(
      ((128 + verticesVisitados * 0.05) * jitter).toFixed(1),
    ),
    relaxamentosBemSucedidos,
    tempoTotalRequisicaoMs,
    conectividadeAlgoritmo: "BFS",
  };
}

/**
 * Mockup: gera estatísticas gerais e bounding box da malha viária carregada (`GET /obter-info-mapa`).
 */
export async function obterInfoMapaMock(): Promise<InfoMapaDTO> {
  await sleep(MOCK_MAP_INFO_DELAY_MS);
  return {
    totalVertices: MOCK_BASE_VERTICES,
    totalArestas: MOCK_BASE_ARESTAS,
    boundingBox: { ...MOCK_BH_BOUNDING_BOX },
  };
}

/**
 * Mockup: envia as coordenadas clicadas para o backend e retorna o vértice mais próximo
 * com pequeno deslocamento simulado (snap) e nome de rua opcional (`GET /no-mais-proximo`).
 */
export async function buscarVerticeMaisProximoMock(
  coordenada: Coordenadas,
): Promise<Vertice> {
  await sleep(MOCK_VERTEX_DELAY_MS);

  nextMockVertexId += 1;

  // Deterministic small snap offset (~60-140m) so the user perceives snapping from clicked point to vertex.
  const angle = (nextMockVertexId * 1.37) % (2 * Math.PI);
  const offsetDeg = 0.0009;
  const snappedLat = coordenada.latitude + Math.sin(angle) * offsetDeg;
  const snappedLng = coordenada.longitude + Math.cos(angle) * offsetDeg;

  const streetCandidate = MOCK_STREETS[nextMockVertexId % MOCK_STREETS.length];

  return {
    id: nextMockVertexId,
    latitude: snappedLat,
    longitude: snappedLng,
    ...(streetCandidate ? { nomeRua: streetCandidate } : {}),
  };
}

export interface CalcularRotaMockOptions {
  criterio?: TipoPeso;
  algoritmo?: AlgoritmoRota;
}

/**
 * Mockup: recebe uma lista de vértices, critério e algoritmo, e gera `RotaCalculadaDTO`
 * ou `RotaInvalidaDTO` conforme contrato da API (`POST /calcular-rota`) e Seção 5.2.
 */
export async function calcularRotaMock(
  vertices: Vertice[],
  options: CalcularRotaMockOptions = {},
): Promise<ResultadoRota> {
  const startedAt = performance.now();
  const criterio: TipoPeso = options.criterio ?? "Distancia";
  const algoritmo: AlgoritmoRota = options.algoritmo ?? "Dijkstra";

  const delayMs =
    algoritmo === "BellmanFord" ? MOCK_ROUTE_DELAY_MS * 2.2 : MOCK_ROUTE_DELAY_MS;
  await sleep(delayMs);

  if (vertices.length < 2) {
    return {
      sucesso: false,
      conectado: false,
      mensagem: "Selecione ao menos dois pontos válidos para calcular a rota.",
      algoritmo,
      criterio,
    };
  }

  const origem: Coordenadas = {
    latitude: vertices[0].latitude,
    longitude: vertices[0].longitude,
  };
  const destino: Coordenadas = {
    latitude: vertices[1].latitude,
    longitude: vertices[1].longitude,
  };

  const ambosNaMalha =
    isWithinBoundingBox(origem, MOCK_BH_BOUNDING_BOX) &&
    isWithinBoundingBox(destino, MOCK_BH_BOUNDING_BOX);

  if (!ambosNaMalha) {
    return {
      sucesso: false,
      conectado: false,
      mensagem:
        "Origem e destino estão em componentes desconectados do mapa urbano.",
      algoritmo,
      criterio,
    };
  }

  const caminho = gerarCaminhoSimulado(origem, destino, criterio);
  const distanciaTotalMetros = calcularComprimentoCaminhoMetros(caminho);
  const velocidadeMediaKmh = criterio === "Tempo" ? 52 : 32;
  const tempoTotalSegundos = (3.6 * distanciaTotalMetros) / velocidadeMediaKmh;
  const tempoTotalRequisicaoMs = Number(
    (performance.now() - startedAt).toFixed(2),
  );

  return {
    sucesso: true,
    conectado: true,
    distanciaTotalMetros,
    tempoTotalSegundos,
    caminho,
    algoritmo,
    criterio,
    metricas: gerarMetricasBenchmarkMock(
      distanciaTotalMetros,
      algoritmo,
      criterio,
      tempoTotalRequisicaoMs,
    ),
  };
}
