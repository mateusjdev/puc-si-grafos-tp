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
    }
}
