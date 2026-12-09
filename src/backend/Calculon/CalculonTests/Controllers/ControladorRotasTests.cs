using Calculon.Algoritmos;
using Calculon.Controllers;
using Calculon.Controllers.Dtos;
using Calculon.Core;
using Calculon.Geoprocessamento;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace Calculon.Controllers.Tests
{
    [TestClass]
    public class ControladorRotasTests
    {
        private string _diretorioTemp = string.Empty;
        private Grafo _grafo = null!;
        private ChunkLoader _chunkLoader = null!;
        private SpatialNearestNodeFinder _nearestNodeFinder = null!;
        private MotorDeAlgoritmos _motor = null!;
        private ControladorRotas _controller = null!;

        [TestInitialize]
        public void Setup()
        {
            _diretorioTemp = Path.Combine(
                Path.GetTempPath(),
                $"calculon_controller_tests_{Guid.NewGuid():N}");

            GeradorMalhaBhMock.GerarEmDiretorio(_diretorioTemp, numLinhas: 12, numColunas: 12, blocosLinhas: 3, blocosColunas: 3);

            _grafo = new Grafo();
            _chunkLoader = new ChunkLoader(_grafo, _diretorioTemp);
            _nearestNodeFinder = new SpatialNearestNodeFinder(_grafo, _chunkLoader);
            _motor = new MotorDeAlgoritmos();
            _controller = new ControladorRotas(
                NullLogger<ControladorRotas>.Instance,
                new Util(),
                _grafo,
                _chunkLoader,
                _nearestNodeFinder,
                _motor);
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_diretorioTemp))
            {
                Directory.Delete(_diretorioTemp, recursive: true);
            }
        }

        [TestMethod]
        public void ObterInfoMapa_DeveRetornar200ComBoundingBoxBh()
        {
            ActionResult<InformacoesMapa> result = _controller.ObterInfoMapa();

            var ok = result.Result as OkObjectResult;
            Assert.IsNotNull(ok);
            var info = ok.Value as InformacoesMapa;
            Assert.IsNotNull(info);
            Assert.AreEqual(144, info.TotalVertices);
            Assert.IsTrue(info.TotalArestas > 0);
            Assert.AreEqual(GeradorMalhaBhMock.BoundingBoxBh, info.BoundingBox);
        }

        [TestMethod]
        public void ObterMalhaCarregada_GrafoVazio_DeveRetornar200ComListasVazias()
        {
            ActionResult<MalhaCarregadaDTO> result = _controller.ObterMalhaCarregada();

            var ok = result.Result as OkObjectResult;
            Assert.IsNotNull(ok);
            var malha = ok.Value as MalhaCarregadaDTO;
            Assert.IsNotNull(malha);
            Assert.AreEqual(0, malha.TotalVertices);
            Assert.AreEqual(0, malha.TotalArestas);
            Assert.AreEqual(0, malha.Vertices.Count);
            Assert.AreEqual(0, malha.Arestas.Count);
        }

        [TestMethod]
        public void ObterMalhaCarregada_AposCarregarChunk_DeveRetornarVerticesEArestasEmMemoria()
        {
            _controller.NoMaisProximo(-19.9191, -43.9386);

            ActionResult<MalhaCarregadaDTO> result = _controller.ObterMalhaCarregada();

            var ok = result.Result as OkObjectResult;
            Assert.IsNotNull(ok);
            var malha = ok.Value as MalhaCarregadaDTO;
            Assert.IsNotNull(malha);
            Assert.IsTrue(malha.TotalVertices > 0);
            Assert.IsTrue(malha.TotalArestas > 0);
            Assert.AreEqual(malha.TotalVertices, malha.Vertices.Count);
            Assert.AreEqual(malha.TotalArestas, malha.Arestas.Count);

            var ids = malha.Vertices.Select(v => v.Id).ToHashSet();
            Assert.IsTrue(malha.Arestas.All(a => ids.Contains(a.OrigemId) && ids.Contains(a.DestinoId)));
        }

        [TestMethod]
        public void NoMaisProximo_CoordenadaValidaEmBh_DeveRetornar200ComVerticeDTO()
        {
            ActionResult<VerticeDTO> result = _controller.NoMaisProximo(-19.9191, -43.9386);

            var ok = result.Result as OkObjectResult;
            Assert.IsNotNull(ok);
            var dto = ok.Value as VerticeDTO;
            Assert.IsNotNull(dto);
            Assert.IsTrue(dto.Id > 0);
            Assert.AreEqual(dto.Latitude, dto.Coordenadas.Latitude);
            Assert.AreEqual(dto.Longitude, dto.Coordenadas.Longitude);
        }

        [TestMethod]
        public void NoMaisProximo_CoordenadaForaDoMapa_DeveRetornar400()
        {
            ActionResult<VerticeDTO> result = _controller.NoMaisProximo(0.0, 0.0);

            Assert.IsInstanceOfType<BadRequestObjectResult>(result.Result);
        }

        [TestMethod]
        public void CalcularRota_DoisVerticeIds_DeveRetornar200ComCaminhoEMetricas()
        {
            var v1 = ((OkObjectResult)_controller.NoMaisProximo(-19.98, -44.01).Result!).Value as VerticeDTO;
            var v2 = ((OkObjectResult)_controller.NoMaisProximo(-19.86, -43.90).Result!).Value as VerticeDTO;
            Assert.IsNotNull(v1);
            Assert.IsNotNull(v2);

            var request = new CalcularRotaRequestDTO(
                VerticeIds: new[] { v1.Id, v2.Id },
                Criterio: "Distancia",
                Algoritmo: "Dijkstra");

            ActionResult result = _controller.CalcularRota(request);

            var ok = result as OkObjectResult;
            Assert.IsNotNull(ok);
            var rota = ok.Value as RotaCalculadaDTO;
            Assert.IsNotNull(rota);
            Assert.IsTrue(rota.Sucesso);
            Assert.IsTrue(rota.Conectado);
            Assert.IsTrue(rota.DistanciaTotalMetros > 0);
            Assert.IsTrue(rota.TempoTotalSegundos > 0);
            Assert.IsTrue(rota.Caminho.Count >= 2);
            Assert.AreEqual("Dijkstra", rota.Algoritmo);
            Assert.AreEqual("Distancia", rota.Criterio);
            Assert.AreEqual("DFS", rota.Metricas.ConectividadeAlgoritmo);
            Assert.IsTrue(rota.Metricas.VerticesVisitados > 0);
            Assert.IsTrue(rota.Metricas.ArestasExploradas > 0);
            Assert.IsTrue(rota.Metricas.RelaxamentosBemSucedidos > 0);
        }

        [TestMethod]
        public void CalcularRota_MultiPoiComTresVerticeIds_DeveRetornar200()
        {
            var v1 = ((OkObjectResult)_controller.NoMaisProximo(-19.99, -44.02).Result!).Value as VerticeDTO;
            var v2 = ((OkObjectResult)_controller.NoMaisProximo(-19.91, -43.94).Result!).Value as VerticeDTO;
            var v3 = ((OkObjectResult)_controller.NoMaisProximo(-19.84, -43.89).Result!).Value as VerticeDTO;
            Assert.IsNotNull(v1);
            Assert.IsNotNull(v2);
            Assert.IsNotNull(v3);

            var request = new CalcularRotaRequestDTO(
                VerticeIds: new[] { v1.Id, v2.Id, v3.Id },
                Criterio: "Tempo",
                Algoritmo: "Dijkstra");

            ActionResult result = _controller.CalcularRota(request);

            var ok = result as OkObjectResult;
            Assert.IsNotNull(ok);
            var rota = ok.Value as RotaCalculadaDTO;
            Assert.IsNotNull(rota);
            Assert.IsTrue(rota.Sucesso);
            Assert.AreEqual("Tempo", rota.Criterio);
            Assert.AreEqual(3, rota.OrdemVertices.Count);
            Assert.IsTrue(rota.Caminho.Count >= 3);
        }

        [TestMethod]
        public void CalcularRota_FallbackPorCoordenadas_DeveRetornar200()
        {
            var request = new CalcularRotaRequestDTO(
                Pontos: new[]
                {
                    new Coordenadas(Longitude: -43.98, Latitude: -19.95),
                    new Coordenadas(Longitude: -43.92, Latitude: -19.89)
                });

            ActionResult result = _controller.CalcularRota(request);

            var ok = result as OkObjectResult;
            Assert.IsNotNull(ok);
            var rota = ok.Value as RotaCalculadaDTO;
            Assert.IsNotNull(rota);
            Assert.IsTrue(rota.Sucesso);
            Assert.IsTrue(rota.DistanciaTotalMetros > 0);
        }

        [TestMethod]
        public void CalcularRota_VerticesDesconectados_DeveRetornar400ComRotaInvalidaDTO()
        {
            var v1 = ((OkObjectResult)_controller.NoMaisProximo(-19.95, -43.98).Result!).Value as VerticeDTO;
            Assert.IsNotNull(v1);

            // Adiciona um vértice isolado no grafo sem arestas incidentes.
            var isolado = new Vertice(999_999, -19.92, -43.93);
            _grafo.AdicionarVertice(isolado);

            var request = new CalcularRotaRequestDTO(
                VerticeIds: new[] { v1.Id, isolado.Id });

            ActionResult result = _controller.CalcularRota(request);

            var badRequest = result as BadRequestObjectResult;
            Assert.IsNotNull(badRequest);
            var invalida = badRequest.Value as RotaInvalidaDTO;
            Assert.IsNotNull(invalida);
            Assert.IsFalse(invalida.Sucesso);
            Assert.IsFalse(invalida.Conectado);
        }

        [TestMethod]
        public void CalcularRota_BellmanFord_DeveRetornar200()
        {
            var request = new CalcularRotaRequestDTO(
                Pontos: new[]
                {
                    new Coordenadas(Longitude: -43.98, Latitude: -19.95),
                    new Coordenadas(Longitude: -43.92, Latitude: -19.89)
                },
                Algoritmo: "BellmanFord");

            ActionResult result = _controller.CalcularRota(request);

            var ok = result as OkObjectResult;
            Assert.IsNotNull(ok);
            var rota = ok.Value as RotaCalculadaDTO;
            Assert.IsNotNull(rota);
            Assert.IsTrue(rota.Sucesso);
            Assert.AreEqual("BellmanFord", rota.Algoritmo);
        }
    }
}
