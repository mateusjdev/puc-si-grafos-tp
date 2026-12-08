import "@typespec/http";

using Http;
@service(#{ title: "Calculon" })
namespace Calculon;

scalar double extends float64;
scalar long extends int64;

model Coordenadas {
    longitude: double;
    latitude: double;
}

model VerticeDTO {
    id: int64;
    latitude: double;
    longitude: double;
    coordenadas: Coordenadas;
    nomeRua?: string;
}

model MetricasDTO {
    tempoExecucaoMs: double;
    verticesVisitados: long;
    arestasExploradas: long;
    memoriaEstimadaKB: double;
    tempoTotalRequisicaoMs?: double;
    conectividadeAlgoritmo?: "BFS" | "DFS";
}

model CalcularRotaRequestDTO {
    verticeIds?: long[];
    pontos?: Coordenadas[];
    criterio?: "Distancia" | "Tempo";
    algoritmo?: "Dijkstra" | "BellmanFord";
    retornarAOrigem?: boolean;
}

model RotaCalculadaDTO {
    @statusCode statusCode: 200;
    sucesso: true;
    conectado: true;
    distanciaTotalMetros: double;
    tempoTotalSegundos: double;
    caminho: Coordenadas[];
    ordemVertices: long[];
    metricas: MetricasDTO;
    algoritmo: string;
    criterio: string;
}

model RotaInvalidaDTO {
    @statusCode statusCode: 400;
    sucesso: false;
    conectado: false;
    mensagem: string;
    algoritmo: string;
    criterio: string;
}

model BoundingBox {
    minLat: double;
    maxLat: double;
    minLong: double;
    maxLong: double;
}

// Utilidade no Front: O Leaflet usa a `boundingBox` para ajustar o zoom e centralizar o mapa automaticamente (`map.fitBounds()`) na área da cidade carregada.

model InfoMapaDTO {
    @statusCode statusCode: 200;
    totalVertices: long;
    totalArestas: long;
    boundingBox: BoundingBox;
}

model VerticeMalhaDTO {
    id: long;
    latitude: double;
    longitude: double;
}

model ArestaMalhaDTO {
    origemId: long;
    destinoId: long;
}

model MalhaCarregadaDTO {
    @statusCode statusCode: 200;
    totalVertices: long;
    totalArestas: long;
    vertices: VerticeMalhaDTO[];
    arestas: ArestaMalhaDTO[];
}

// TODO: ListarPOIs()
// TODO: PesquisarPOIs()
@route("/api")
interface Mapa {
    @post
    @route("/calcular-rota")
    CalcularRota(@body request: CalcularRotaRequestDTO): RotaCalculadaDTO | RotaInvalidaDTO;

    @get
    @route("/obter-info-mapa")
    ObterInfoMapa(): InfoMapaDTO;

    @get
    @route("/no-mais-proximo")
    NoMaisProximo(@query latitude: double, @query longitude: double): VerticeDTO;

    @get
    @route("/malha-carregada")
    ObterMalhaCarregada(): MalhaCarregadaDTO;
}
