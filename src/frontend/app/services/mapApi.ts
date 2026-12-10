import type {
  AlgoritmoRota,
  CalcularRotaRequestDTO,
  Coordenadas,
  InfoMapaDTO,
  MalhaCarregadaDTO,
  ResultadoRota,
  RotaInvalidaDTO,
  TipoPeso,
  Vertice,
} from "~/types/map";

const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL ?? "").replace(
  /\/+$/,
  "",
);

function buildApiUrl(path: string): string {
  const normalizedPath = path.startsWith("/") ? path : `/${path}`;
  return `${API_BASE_URL}/api${normalizedPath}`;
}

interface BackendVerticeDTO {
  id: number;
  latitude?: number;
  longitude?: number;
  coordenadas?: Coordenadas;
  nomeRua?: string;
}

function isRotaInvalidaDTO(value: unknown): value is RotaInvalidaDTO {
  return (
    typeof value === "object" &&
    value !== null &&
    "sucesso" in value &&
    (value as { sucesso: unknown }).sucesso === false &&
    "mensagem" in value &&
    typeof (value as { mensagem: unknown }).mensagem === "string"
  );
}

/**
 * Obtém estatísticas gerais e bounding box da malha viária carregada (`GET /api/obter-info-mapa`).
 */
export async function obterInfoMapa(): Promise<InfoMapaDTO> {
  const response = await fetch(buildApiUrl("/obter-info-mapa"), {
    method: "GET",
    headers: { Accept: "application/json" },
  });

  if (!response.ok) {
    throw new Error(
      `Falha ao carregar informações do mapa (HTTP ${response.status}).`,
    );
  }

  return (await response.json()) as InfoMapaDTO;
}

/**
 * Obtém todos os vértices e arestas atualmente carregados na memória do grafo (`GET /api/malha-carregada`).
 */
export async function obterMalhaCarregada(): Promise<MalhaCarregadaDTO> {
  const response = await fetch(buildApiUrl("/malha-carregada"), {
    method: "GET",
    headers: { Accept: "application/json" },
  });

  if (!response.ok) {
    throw new Error(
      `Falha ao carregar malha do grafo (HTTP ${response.status}).`,
    );
  }

  return (await response.json()) as MalhaCarregadaDTO;
}

function extractBackendErrorMessage(value: unknown): string | null {
  if (
    typeof value === "object" &&
    value !== null &&
    "mensagem" in value &&
    typeof (value as { mensagem: unknown }).mensagem === "string"
  ) {
    const trimmed = (value as { mensagem: string }).mensagem.trim();
    return trimmed.length > 0 ? trimmed : null;
  }
  return null;
}

/**
 * Envia as coordenadas clicadas para o backend e retorna o vértice mais próximo
 * no grafo (`GET /api/no-mais-proximo?latitude=...&longitude=...`).
 */
export async function buscarVerticeMaisProximo(
  coordenada: Coordenadas,
): Promise<Vertice> {
  const params = new URLSearchParams({
    latitude: String(coordenada.latitude),
    longitude: String(coordenada.longitude),
  });

  let response: Response;
  try {
    response = await fetch(
      `${buildApiUrl("/no-mais-proximo")}?${params.toString()}`,
      {
        method: "GET",
        headers: { Accept: "application/json" },
      },
    );
  } catch {
    throw new Error(
      "Não foi possível conectar ao servidor para validar o ponto selecionado.",
    );
  }

  if (!response.ok) {
    const errorBody: unknown = await response.json().catch(() => null);
    const backendMessage = extractBackendErrorMessage(errorBody);
    throw new Error(
      backendMessage ??
        `Não foi possível localizar um ponto válido no grafo (HTTP ${response.status}).`,
    );
  }

  const dto = (await response.json()) as BackendVerticeDTO;
  const latitude = dto.latitude ?? dto.coordenadas?.latitude;
  const longitude = dto.longitude ?? dto.coordenadas?.longitude;

  if (typeof latitude !== "number" || typeof longitude !== "number") {
    throw new Error("Resposta inválida do servidor ao resolver vértice.");
  }

  return {
    id: dto.id,
    latitude,
    longitude,
    ...(dto.nomeRua ? { nomeRua: dto.nomeRua } : {}),
  };
}

export interface CalcularRotaOptions {
  criterio?: TipoPeso;
  algoritmo?: AlgoritmoRota;
  retornarAOrigem?: boolean;
}

/**
 * Solicita o cálculo de rota ótima ao backend (`POST /api/calcular-rota`).
 * Retorna `RotaCalculadaDTO` em 200 OK ou `RotaInvalidaDTO` em erros de domínio/rede.
 */
export async function calcularRota(
  vertices: Vertice[],
  options: CalcularRotaOptions = {},
): Promise<ResultadoRota> {
  const criterio: TipoPeso = options.criterio ?? "Distancia";
  const algoritmo: AlgoritmoRota = options.algoritmo ?? "Dijkstra";

  if (vertices.length < 2) {
    return {
      sucesso: false,
      conectado: false,
      mensagem: "Selecione ao menos dois pontos válidos para calcular a rota.",
      algoritmo,
      criterio,
    };
  }

  const payload: CalcularRotaRequestDTO = {
    verticeIds: vertices.map((v) => v.id),
    criterio,
    algoritmo,
    retornarAOrigem: options.retornarAOrigem ?? false,
  };

  try {
    const response = await fetch(buildApiUrl("/calcular-rota"), {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Accept: "application/json",
      },
      body: JSON.stringify(payload),
    });

    const data: unknown = await response.json().catch(() => null);

    if (response.ok && data !== null) {
      return data as ResultadoRota;
    }

    if (isRotaInvalidaDTO(data)) {
      return data;
    }

    return {
      sucesso: false,
      conectado: false,
      mensagem: `Erro ao calcular rota no servidor (HTTP ${response.status}).`,
      algoritmo,
      criterio,
    };
  } catch {
    return {
      sucesso: false,
      conectado: false,
      mensagem: "Não foi possível conectar ao servidor para calcular a rota.",
      algoritmo,
      criterio,
    };
  }
}
