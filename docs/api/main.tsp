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
    coordenadas: Coordenadas;
}

model MetricasDTO {
    tempoExecucaoMs: double;
    verticesVisitados: long;
    arestasExploradas: long;
    memoriaEstimadaKB: double;
}

model RotaCalculadaDTO {
    @statusCode statusCode: 200;
    sucesso: true;
    conectado: true;
    distanciaTotalMetros: double;
    tempoTotalSegundos: double;
    caminho: Coordenadas[];
    metricas: MetricasDTO;
}

model RotaInvalidaDTO {
    @statusCode statusCode: 400;
    sucesso: false;
    conectado: false;
    mensagem: "Origem e destino estão em componentes desconectados do mapa urbano.";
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

// TODO: ListarPOIs()
// TODO: PesquisarPOIs()
interface Mapa {
    // TODO: Critério
    // TODO: Algoritmo
    @post
    @route("/calcular-rota")
    CalcularRota(@body pontos: Coordenadas[]): RotaCalculadaDTO | RotaInvalidaDTO;

    @get
    @route("/obter-info-mapa")
    ObterInfoMapa(): InfoMapaDTO;

    @get
    @route("/no-mais-proximo")
    NoMaisProximo(@query coordenada: Coordenadas): VerticeDTO;
}
