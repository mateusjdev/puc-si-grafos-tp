using Calculon.Core;
using Calculon.Geoprocessamento;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Calculon.Geoprocessamento.Tests
{
    [TestClass]
    public class SpatialNearestNodeFinderTests
    {
        [TestMethod]
        public void FindNearest_AcionaEnsureLoadedERetornaVerticeMaisProximoViaHaversine()
        {
            using BhPlanarGridTestGenerator.GeneratedBhGrid grid = BhPlanarGridTestGenerator.Gerar();
            var grafo = new Grafo();
            var loader = new ChunkLoader(grafo, grid.Diretorio);
            var finder = new SpatialNearestNodeFinder(grafo, loader);

            // Ponto arbitrário deslocado entre nós da grade no centro de BH.
            var cliqueArbitrario = new Coordenadas(Longitude: -43.9412, Latitude: -19.9173);
            (int Linha, int Coluna) blocoEsperado = grid.ResolverBlocoEsperado(cliqueArbitrario);

            Vertice? encontrado = finder.FindNearest(cliqueArbitrario);

            Assert.IsNotNull(encontrado);
            Assert.AreEqual(1, loader.BlocosCarregados.Count);
            Assert.IsTrue(loader.BlocosCarregados.Contains(blocoEsperado));

            // Calcula o vértice mais próximo esperado entre os nós do bloco carregado via Haversine.
            Vertice esperado = grid.VerticesPorBloco[blocoEsperado].Values
                .OrderBy(v => CalculoGeodesico.CalcularDistanciaHaversineMetros(
                    cliqueArbitrario.Latitude,
                    cliqueArbitrario.Longitude,
                    v.Latitude,
                    v.Longitude))
                .First();

            Assert.AreEqual(esperado.Id, encontrado.Id);
            Assert.AreEqual(esperado.Latitude, encontrado.Latitude);
            Assert.AreEqual(esperado.Longitude, encontrado.Longitude);
        }

        [TestMethod]
        public void FindNearest_ChunkSemVerticesEmGrafoVazio_RetornaNull()
        {
            using BhPlanarGridTestGenerator.GeneratedBhGrid grid = BhPlanarGridTestGenerator.Gerar();
            File.Delete(Path.Combine(grid.Diretorio, "chunk_0_0.json"));

            var grafo = new Grafo();
            var loader = new ChunkLoader(grafo, grid.Diretorio);
            var finder = new SpatialNearestNodeFinder(grafo, loader);

            var pontoEmBlocoVazio = new Coordenadas(
                Longitude: BhPlanarGridTestGenerator.BoundingBoxBh.MinLong + 0.001,
                Latitude: BhPlanarGridTestGenerator.BoundingBoxBh.MinLat + 0.001);

            Vertice? resultado = finder.FindNearest(pontoEmBlocoVazio);

            Assert.IsNull(resultado);
            Assert.IsTrue(loader.BlocosCarregados.Contains((0, 0)));
        }

        [TestMethod]
        public void KdTree_FindNearestMantemDistanciaHaversineProximoAoAntimeridiano()
        {
            var vertices = new List<Vertice>
            {
                new(1, 0.0, 179.9),
                new(2, 0.0, -179.6),
                new(3, 10.0, -179.9),
                new(4, -10.0, 179.8)
            };
            var coordenada = new Coordenadas(Longitude: -179.9, Latitude: 0.0);
            var arvore = new KdTree(vertices);

            Vertice? encontrado = arvore.FindNearest(coordenada);
            Vertice esperado = vertices
                .OrderBy(v => CalculoGeodesico.CalcularDistanciaHaversineMetros(
                    coordenada.Latitude,
                    coordenada.Longitude,
                    v.Latitude,
                    v.Longitude))
                .First();

            Assert.IsNotNull(encontrado);
            Assert.AreEqual(esperado.Id, encontrado.Id);
            Assert.AreEqual(1L, encontrado.Id);
        }

        [TestMethod]
        public void KdTree_FindNearestEmEmpatePreservaOrdemOriginal()
        {
            var primeiro = new Vertice(1, 0.0, -1.0);
            var segundo = new Vertice(2, 0.0, 1.0);
            var arvore = new KdTree(new[] { primeiro, segundo });

            Vertice? encontrado = arvore.FindNearest(new Coordenadas(Longitude: 0.0, Latitude: 0.0));

            Assert.AreSame(primeiro, encontrado);
        }

        [TestMethod]
        public void KdTree_FindNearestConcordaComHaversineEmCoordenadasGlobais()
        {
            var aleatorio = new Random(42);
            var vertices = Enumerable.Range(1, 200)
                .Select(id => new Vertice(
                    id,
                    aleatorio.NextDouble() * 178.0 - 89.0,
                    aleatorio.NextDouble() * 360.0 - 180.0))
                .ToList();
            var arvore = new KdTree(vertices);

            for (int i = 0; i < 50; i++)
            {
                var coordenada = new Coordenadas(
                    Longitude: aleatorio.NextDouble() * 360.0 - 180.0,
                    Latitude: aleatorio.NextDouble() * 180.0 - 90.0);
                Vertice esperado = vertices
                    .OrderBy(v => CalculoGeodesico.CalcularDistanciaHaversineMetros(
                        coordenada.Latitude,
                        coordenada.Longitude,
                        v.Latitude,
                        v.Longitude))
                    .First();

                Vertice? encontrado = arvore.FindNearest(coordenada);

                Assert.IsNotNull(encontrado);
                Assert.AreEqual(esperado.Id, encontrado.Id);
            }
        }

        [TestMethod]
        public void FindNearest_ReindexaQuandoNovosVerticesSaoAdicionados()
        {
            using BhPlanarGridTestGenerator.GeneratedBhGrid grid = BhPlanarGridTestGenerator.Gerar();
            var grafo = new Grafo();
            var finder = new SpatialNearestNodeFinder(grafo, new ChunkLoader(grafo, grid.Diretorio));
            var coordenada = new Coordenadas(Longitude: -43.9412, Latitude: -19.9173);

            Assert.IsNotNull(finder.FindNearest(coordenada));
            var novoVertice = new Vertice(999_999, coordenada.Latitude, coordenada.Longitude);
            grafo.AdicionarVertice(novoVertice);

            Vertice? encontrado = finder.FindNearest(coordenada);

            Assert.AreSame(novoVertice, encontrado);
        }
    }
}
