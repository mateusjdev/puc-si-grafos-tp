import type { Coordenadas, RotaCalculada, Vertice } from "~/types/map";

const MOCK_VERTEX_DELAY_MS = 700;
const MOCK_ROUTE_DELAY_MS = 250;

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

/**
 * Mockup: envia as coordenadas clicadas para o backend e retorna o vértice mais próximo
 * com pequeno deslocamento simulado (snap) e nome de rua opcional.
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

/**
 * Mockup: recebe uma lista de vértices e retorna a rota simulada.
 * No mockup atual, traça apenas uma reta do primeiro POI até o segundo.
 */
export async function calcularRotaMock(
  vertices: Vertice[],
): Promise<RotaCalculada> {
  await sleep(MOCK_ROUTE_DELAY_MS);

  if (vertices.length < 2) {
    return {
      caminho: [],
      distanciaTotalMetros: 0,
    };
  }

  const primeiro = vertices[0];
  const segundo = vertices[1];

  const origem: Coordenadas = {
    latitude: primeiro.latitude,
    longitude: primeiro.longitude,
  };
  const destino: Coordenadas = {
    latitude: segundo.latitude,
    longitude: segundo.longitude,
  };

  return {
    caminho: [origem, destino],
    distanciaTotalMetros: calcularDistanciaHaversineMetros(origem, destino),
  };
}
