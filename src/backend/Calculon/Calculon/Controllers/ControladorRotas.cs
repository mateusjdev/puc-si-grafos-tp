using System.Diagnostics;
using Calculon.Algoritmos;
using Calculon.Controllers.Dtos;
using Calculon.Core;
using Calculon.Geoprocessamento;
using Microsoft.AspNetCore.Mvc;

namespace Calculon.Controllers
{
    [ApiController]
    [Route("api")]
    public class ControladorRotas : ControllerBase
    {
        private const string MensagemDesconectado =
            "Origem e destino estão em componentes desconectados do mapa urbano.";

        private static readonly object MapaSyncLock = new();

        private readonly Util _util;
        private readonly Grafo _grafo;
        private readonly ChunkLoader _chunkLoader;
        private readonly SpatialNearestNodeFinder _nearestNodeFinder;
        private readonly MotorDeAlgoritmos _motorDeAlgoritmos;
        private readonly ILogger<ControladorRotas> _logger;

        public ControladorRotas(
            ILogger<ControladorRotas> logger,
            Util util,
            Grafo grafo,
            ChunkLoader chunkLoader,
            SpatialNearestNodeFinder nearestNodeFinder,
            MotorDeAlgoritmos motorDeAlgoritmos)
        {
            _logger = logger;
            _util = util;
            _grafo = grafo;
            _chunkLoader = chunkLoader;
            _nearestNodeFinder = nearestNodeFinder;
            _motorDeAlgoritmos = motorDeAlgoritmos;
        }

        [HttpGet("ping")]
        public string Ping()
        {
            var res = _util.Ping();
            _logger.LogInformation("Ping: {PingResult}", res);
            return res;
        }

        /// <summary>
        /// Retorna estatísticas gerais e bounding box da malha viária carregada.
        /// </summary>
        [HttpGet("obter-info-mapa")]
        [ProducesResponseType(typeof(InformacoesMapa), StatusCodes.Status200OK)]
        public ActionResult<InformacoesMapa> ObterInfoMapa()
        {
            InformacoesMapa info = _chunkLoader.ObterMetadados();
            return Ok(info);
        }

        /// <summary>
        /// Retorna todos os vértices e arestas atualmente carregados na memória do grafo.
        /// </summary>
        [HttpGet("malha-carregada")]
        [ProducesResponseType(typeof(MalhaCarregadaDTO), StatusCodes.Status200OK)]
        public ActionResult<MalhaCarregadaDTO> ObterMalhaCarregada()
        {
            List<VerticeMalhaDTO> verticesDto;
            List<ArestaMalhaDTO> arestasDto;

            lock (MapaSyncLock)
            {
                List<Vertice> vertices = _grafo.ObterVertices();
                List<Aresta> arestas = _grafo.ObterArestas();

                verticesDto = new List<VerticeMalhaDTO>(vertices.Count);
                foreach (Vertice vertice in vertices)
                {
                    verticesDto.Add(new VerticeMalhaDTO(
                        vertice.Id,
                        vertice.Latitude,
                        vertice.Longitude));
                }

                arestasDto = new List<ArestaMalhaDTO>(arestas.Count);
                foreach (Aresta aresta in arestas)
                {
                    arestasDto.Add(new ArestaMalhaDTO(
                        aresta.Origem.Id,
                        aresta.Destino.Id));
                }
            }

            var resposta = new MalhaCarregadaDTO(
                TotalVertices: verticesDto.Count,
                TotalArestas: arestasDto.Count,
                Vertices: verticesDto,
                Arestas: arestasDto);

            return Ok(resposta);
        }

        /// <summary>
        /// Localiza o vértice do grafo geograficamente mais próximo das coordenadas informadas.
        /// </summary>
        [HttpGet("no-mais-proximo")]
        [ProducesResponseType(typeof(VerticeDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<VerticeDTO> NoMaisProximo(
            [FromQuery] double latitude,
            [FromQuery] double longitude)
        {
            if (double.IsNaN(latitude) || double.IsInfinity(latitude) || latitude < -90.0 || latitude > 90.0 ||
                double.IsNaN(longitude) || double.IsInfinity(longitude) || longitude < -180.0 || longitude > 180.0)
            {
                return BadRequest(new { mensagem = "Coordenadas geográficas inválidas." });
            }

            var coordenada = new Coordenadas(Longitude: longitude, Latitude: latitude);
            Vertice? maisProximo;

            try
            {
                lock (MapaSyncLock)
                {
                    maisProximo = _nearestNodeFinder.FindNearest(coordenada);
                }
            }
            catch (ArgumentOutOfRangeException ex)
            {
                _logger.LogWarning(ex, "Coordenada fora dos limites do mapa: ({Lat}, {Lon})", latitude, longitude);
                return BadRequest(new { mensagem = "Coordenada fora dos limites da área coberta pelo mapa." });
            }

            if (maisProximo is null)
            {
                return NotFound(new { mensagem = "Nenhum vértice disponível na região informada." });
            }

            var dto = new VerticeDTO(
                maisProximo.Id,
                maisProximo.Latitude,
                maisProximo.Longitude,
                new Coordenadas(Longitude: maisProximo.Longitude, Latitude: maisProximo.Latitude));

            return Ok(dto);
        }

        /// <summary>
        /// Calcula a rota ótima (2 pontos via Dijkstra/Bellman-Ford ou múltiplos POIs via VrpTspOptimizer)
        /// com pré-verificação de conectividade por DFS e coleta de métricas.
        /// </summary>
        [HttpPost("calcular-rota")]
        [ProducesResponseType(typeof(RotaCalculadaDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(RotaInvalidaDTO), StatusCodes.Status400BadRequest)]
        public ActionResult CalcularRota([FromBody] CalcularRotaRequestDTO? request)
        {
            var swRequisicao = Stopwatch.StartNew();

            if (request is null)
            {
                return BadRequest(CriarRotaInvalida(
                    "Corpo da requisição é obrigatório.",
                    "Dijkstra",
                    "Distancia"));
            }

            string algoritmoNormalizado = string.IsNullOrWhiteSpace(request.Algoritmo)
                ? "Dijkstra"
                : request.Algoritmo.Trim();

            string criterioNormalizado = string.IsNullOrWhiteSpace(request.Criterio)
                ? "Distancia"
                : request.Criterio.Trim();

            if (!TentarResolverCriterio(criterioNormalizado, out ETipoPeso tipoPeso, out string criterioCanonico))
            {
                return BadRequest(CriarRotaInvalida(
                    $"Critério de otimização inválido: '{criterioNormalizado}'. Utilize 'Distancia' ou 'Tempo'.",
                    algoritmoNormalizado,
                    criterioNormalizado));
            }

            if (!TentarResolverAlgoritmo(
                algoritmoNormalizado,
                out ETipoAlgoritmoCaminhoMinimo algoritmo,
                out string algoritmoCanonico))
            {
                return BadRequest(CriarRotaInvalida(
                    $"Algoritmo desconhecido: '{algoritmoNormalizado}'. Utilize 'Dijkstra' ou 'BellmanFord'.",
                    algoritmoNormalizado,
                    criterioCanonico));
            }

            bool temVerticeIds = request.VerticeIds is { Count: > 0 };
            bool temPontos = request.Pontos is { Count: > 0 };

            if (!temVerticeIds && !temPontos)
            {
                return BadRequest(CriarRotaInvalida(
                    "Informe ao menos dois pontos em 'verticeIds' ou 'pontos'.",
                    algoritmoCanonico,
                    criterioCanonico));
            }

            lock (MapaSyncLock)
            {
                List<long> idsResolvidos;
                List<Coordenadas> coordenadasParaCarregar;

                if (temVerticeIds)
                {
                    if (request.VerticeIds!.Count < 2)
                    {
                        return BadRequest(CriarRotaInvalida(
                            "Selecione ao menos dois vértices válidos para calcular a rota.",
                            algoritmoCanonico,
                            criterioCanonico));
                    }

                    idsResolvidos = new List<long>(request.VerticeIds.Count);
                    coordenadasParaCarregar = new List<Coordenadas>(request.VerticeIds.Count);

                    foreach (long id in request.VerticeIds)
                    {
                        Vertice? vertice = _grafo.ObterVertice(id);
                        if (vertice is null)
                        {
                            return BadRequest(CriarRotaInvalida(
                                $"Vértice com ID {id} não encontrado no grafo carregado. Resolva o ponto via GET /api/no-mais-proximo antes de calcular a rota.",
                                algoritmoCanonico,
                                criterioCanonico));
                        }

                        idsResolvidos.Add(vertice.Id);
                        coordenadasParaCarregar.Add(new Coordenadas(Longitude: vertice.Longitude, Latitude: vertice.Latitude));
                    }
                }
                else
                {
                    if (request.Pontos!.Count < 2)
                    {
                        return BadRequest(CriarRotaInvalida(
                            "Selecione ao menos dois pontos válidos para calcular a rota.",
                            algoritmoCanonico,
                            criterioCanonico));
                    }

                    idsResolvidos = new List<long>(request.Pontos.Count);
                    coordenadasParaCarregar = new List<Coordenadas>(request.Pontos.Count);

                    try
                    {
                        foreach (Coordenadas ponto in request.Pontos)
                        {
                            Vertice? maisProximo = _nearestNodeFinder.FindNearest(ponto);
                            if (maisProximo is null)
                            {
                                return BadRequest(CriarRotaInvalida(
                                    "Não foi possível localizar um vértice próximo para um dos pontos informados.",
                                    algoritmoCanonico,
                                    criterioCanonico));
                            }

                            idsResolvidos.Add(maisProximo.Id);
                            coordenadasParaCarregar.Add(new Coordenadas(Longitude: maisProximo.Longitude, Latitude: maisProximo.Latitude));
                        }
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        return BadRequest(CriarRotaInvalida(
                            MensagemDesconectado,
                            algoritmoCanonico,
                            criterioCanonico));
                    }
                }

                try
                {
                    _chunkLoader.EnsureRegionLoaded(coordenadasParaCarregar);
                }
                catch (ArgumentOutOfRangeException)
                {
                    return BadRequest(CriarRotaInvalida(
                        MensagemDesconectado,
                        algoritmoCanonico,
                        criterioCanonico));
                }

                var metricasProfiler = new MetricasProfiler();

                List<long> caminhoCompletoIds;
                List<long> ordemVertices;

                if (idsResolvidos.Count == 2)
                {
                    long origem = idsResolvidos[0];
                    long destino = idsResolvidos[1];

                    ResultadoCaminhoMinimo resultado = _motorDeAlgoritmos.CalcularCaminho(
                        _grafo,
                        origem,
                        destino,
                        tipoPeso,
                        algoritmo,
                        metricasProfiler);

                    if (resultado.CicloNegativo)
                    {
                        return BadRequest(CriarRotaInvalida(
                            "Não é possível determinar o caminho mínimo: há um ciclo negativo alcançável pela origem.",
                            algoritmoCanonico,
                            criterioCanonico));
                    }

                    if (double.IsPositiveInfinity(resultado.DistanciaAte(destino)))
                    {
                        return BadRequest(CriarRotaInvalida(
                            MensagemDesconectado,
                            algoritmoCanonico,
                            criterioCanonico));
                    }

                    caminhoCompletoIds = resultado.CaminhoAte(destino);
                    ordemVertices = new List<long> { origem, destino };
                }
                else
                {
                    long origem = idsResolvidos[0];
                    var pois = idsResolvidos.Skip(1).ToList();

                    ResultadoRota resultadoRota = _motorDeAlgoritmos.ResolverRota(
                        _grafo,
                        origem,
                        pois,
                        tipoPeso,
                        request.RetornarAOrigem,
                        algoritmo,
                        metricasProfiler);

                    if (resultadoRota.CicloNegativo)
                    {
                        return BadRequest(CriarRotaInvalida(
                            "Não é possível determinar a rota: há um ciclo negativo alcançável pela origem.",
                            algoritmoCanonico,
                            criterioCanonico));
                    }

                    if (double.IsPositiveInfinity(resultadoRota.CustoTotal) || resultadoRota.Ordem.Count < 2)
                    {
                        return BadRequest(CriarRotaInvalida(
                            MensagemDesconectado,
                            algoritmoCanonico,
                            criterioCanonico));
                    }

                    ordemVertices = resultadoRota.Ordem.ToList();
                    caminhoCompletoIds = new List<long>();

                    for (int i = 0; i < ordemVertices.Count - 1; i++)
                    {
                        long trechoOrigem = ordemVertices[i];
                        long trechoDestino = ordemVertices[i + 1];

                        ResultadoCaminhoMinimo trecho = _motorDeAlgoritmos.CalcularCaminho(
                            _grafo,
                            trechoOrigem,
                            trechoDestino,
                            tipoPeso,
                            algoritmo,
                            metricasProfiler);

                        if (trecho.CicloNegativo)
                        {
                            return BadRequest(CriarRotaInvalida(
                                "Não é possível determinar a rota: há um ciclo negativo alcançável pela origem.",
                                algoritmoCanonico,
                                criterioCanonico));
                        }

                        if (double.IsPositiveInfinity(trecho.DistanciaAte(trechoDestino)))
                        {
                            return BadRequest(CriarRotaInvalida(
                                MensagemDesconectado,
                                algoritmoCanonico,
                                criterioCanonico));
                        }

                        List<long> idsTrecho = trecho.CaminhoAte(trechoDestino);
                        if (caminhoCompletoIds.Count > 0 && idsTrecho.Count > 0 &&
                            caminhoCompletoIds[^1] == idsTrecho[0])
                        {
                            caminhoCompletoIds.AddRange(idsTrecho.Skip(1));
                        }
                        else
                        {
                            caminhoCompletoIds.AddRange(idsTrecho);
                        }

                    }
                }

                (double distanciaTotalMetros, double tempoTotalSegundos, List<Coordenadas> caminhoCoordenadas) =
                    CalcularTotaisECaminho(caminhoCompletoIds, tipoPeso);

                swRequisicao.Stop();

                MetricasProfiler.MetricasSnapshot metricasCalculadas = metricasProfiler.ObterMetricas();
                double tempoTotalRequisicaoMs = Math.Round(swRequisicao.Elapsed.TotalMilliseconds, 3);

                var metricas = new MetricasDTO(
                    TempoExecucaoMs: metricasCalculadas.TempoExecucaoMs,
                    VerticesVisitados: metricasCalculadas.VerticesVisitados,
                    ArestasExploradas: metricasCalculadas.ArestasExploradas,
                    RelaxamentosBemSucedidos: metricasCalculadas.RelaxamentosBemSucedidos,
                    MemoriaEstimadaKB: metricasCalculadas.MemoriaEstimadaKB,
                    TempoTotalRequisicaoMs: tempoTotalRequisicaoMs,
                    ConectividadeAlgoritmo: "DFS");

                var resposta = new RotaCalculadaDTO(
                    Sucesso: true,
                    Conectado: true,
                    DistanciaTotalMetros: Math.Round(distanciaTotalMetros, 2),
                    TempoTotalSegundos: Math.Round(tempoTotalSegundos, 2),
                    Caminho: caminhoCoordenadas,
                    OrdemVertices: ordemVertices,
                    Metricas: metricas,
                    Algoritmo: algoritmoCanonico,
                    Criterio: criterioCanonico);

                return Ok(resposta);
            }
        }

        private (double DistanciaTotalMetros, double TempoTotalSegundos, List<Coordenadas> Caminho)
            CalcularTotaisECaminho(IReadOnlyList<long> caminhoIds, ETipoPeso tipoPeso)
        {
            var caminho = new List<Coordenadas>(caminhoIds.Count);
            double distanciaTotal = 0.0;
            double tempoTotal = 0.0;

            for (int i = 0; i < caminhoIds.Count; i++)
            {
                Vertice? vertice = _grafo.ObterVertice(caminhoIds[i]);
                if (vertice is not null)
                {
                    caminho.Add(new Coordenadas(Longitude: vertice.Longitude, Latitude: vertice.Latitude));
                }

                if (i + 1 < caminhoIds.Count)
                {
                    long u = caminhoIds[i];
                    long v = caminhoIds[i + 1];

                    Aresta? melhorAresta = null;
                    double menorPeso = double.PositiveInfinity;

                    foreach (Aresta aresta in _grafo.ObterVizinhos(u))
                    {
                        if (aresta.Destino.Id == v)
                        {
                            double peso = aresta.GetPeso(tipoPeso);
                            if (peso < menorPeso)
                            {
                                menorPeso = peso;
                                melhorAresta = aresta;
                            }
                        }
                    }

                    if (melhorAresta is not null)
                    {
                        distanciaTotal += melhorAresta.Distancia;
                        tempoTotal += melhorAresta.Tempo;
                    }
                }
            }

            return (distanciaTotal, tempoTotal, caminho);
        }

        private static bool TentarResolverCriterio(
            string criterio,
            out ETipoPeso tipoPeso,
            out string criterioCanonico)
        {
            if (string.Equals(criterio, "Distancia", StringComparison.OrdinalIgnoreCase))
            {
                tipoPeso = ETipoPeso.Distancia;
                criterioCanonico = "Distancia";
                return true;
            }

            if (string.Equals(criterio, "Tempo", StringComparison.OrdinalIgnoreCase))
            {
                tipoPeso = ETipoPeso.Tempo;
                criterioCanonico = "Tempo";
                return true;
            }

            tipoPeso = ETipoPeso.Distancia;
            criterioCanonico = criterio;
            return false;
        }

        private static bool TentarResolverAlgoritmo(
            string algoritmo,
            out ETipoAlgoritmoCaminhoMinimo tipoAlgoritmo,
            out string algoritmoCanonico)
        {
            if (string.Equals(algoritmo, "Dijkstra", StringComparison.OrdinalIgnoreCase))
            {
                tipoAlgoritmo = ETipoAlgoritmoCaminhoMinimo.Dijkstra;
                algoritmoCanonico = "Dijkstra";
                return true;
            }

            if (string.Equals(algoritmo, "BellmanFord", StringComparison.OrdinalIgnoreCase))
            {
                tipoAlgoritmo = ETipoAlgoritmoCaminhoMinimo.BellmanFord;
                algoritmoCanonico = "BellmanFord";
                return true;
            }

            tipoAlgoritmo = ETipoAlgoritmoCaminhoMinimo.Dijkstra;
            algoritmoCanonico = algoritmo;
            return false;
        }

        private static RotaInvalidaDTO CriarRotaInvalida(
            string mensagem,
            string algoritmo,
            string criterio)
        {
            return new RotaInvalidaDTO(
                Sucesso: false,
                Conectado: false,
                Mensagem: mensagem,
                Algoritmo: algoritmo,
                Criterio: criterio);
        }
    }
}
