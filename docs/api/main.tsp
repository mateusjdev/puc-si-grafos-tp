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

model Vertice {
    id: int64;
    coordenadas: Coordenadas;
}

model RotaCalculada {
    @statusCode statusCode: 200;
    sucesso: true;
    conectado: true;
    distanciaTotalMetros: double;
    tempoTotalSegundos: double;
    caminho: Coordenadas[];
    metricas: {
        tempoExecucaoMs: double;
        verticesVisitados: long;
        arestasExploradas: long;
        memoriaEstimadaKB: double;
    };
}

model RotaInvalida {
    @statusCode statusCode: 400;
    sucesso: false;
    conectado: false;
    mensagem: "Origem e destino estão em componentes desconectados do mapa urbano.";
}

// Utilidade no Front: O Leaflet usa a `boundingBox` para ajustar o zoom e centralizar o mapa automaticamente (`map.fitBounds()`) na área da cidade carregada.

model InformacoesMapa {
    @statusCode statusCode: 200;
    totalVertices: long;
    totalArestas: long;
    boundingBox: {
        minLat: double;
        maxLat: double;
        minLong: double;
        maxLong: double;
    };
}

// TODO: ListarPOIs()
// TODO: PesquisarPOIs()
interface Mapa {
    // TODO: Critério
    // TODO: Algoritmo
    @post
    @route("/calcular-rota")
    Calcular(@body coordenadas: Coordenadas[]): RotaCalculada | RotaInvalida;

    @get
    @route("/obter-info-mapa")
    ObterInformacoesMapa(): InformacoesMapa;

    @get
    @route("no-mais-proximo")
    NoMaisProximo(@query coordenadas: Coordenadas): Vertice;
}
