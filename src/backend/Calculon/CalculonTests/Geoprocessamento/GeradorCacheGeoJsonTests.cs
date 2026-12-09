using Calculon.Core;
using Calculon.Geoprocessamento;
using Calculon.Parsing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Calculon.Geoprocessamento.Tests
{
    [TestClass]
    public class GeradorCacheGeoJsonTests
    {
        private const string GeoJsonBase = """
        {
          "type": "FeatureCollection",
          "features": [
            {
              "type": "Feature",
              "properties": {
                "highway": "primary",
                "maxspeed": "60",
                "oneway": "no",
                "lanes": "2"
              },
              "geometry": {
                "type": "LineString",
                "coordinates": [
                  [-43.9400, -19.9200],
                  [-43.9350, -19.9200],
                  [-43.9350, -19.9150]
                ]
              }
            }
          ]
        }
        """;

        private const string GeoJsonModificado = """
        {
          "type": "FeatureCollection",
          "features": [
            {
              "type": "Feature",
              "properties": {
                "highway": "primary",
                "maxspeed": "60",
                "oneway": "no",
                "lanes": "2"
              },
              "geometry": {
                "type": "LineString",
                "coordinates": [
                  [-43.9400, -19.9200],
                  [-43.9350, -19.9200],
                  [-43.9350, -19.9150],
                  [-43.9300, -19.9150]
                ]
              }
            }
          ]
        }
        """;

        [TestMethod]
        public void GarantirCache_GeraChunksCompatíveisComChunkLoaderEReutilizaCache()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"calculon_test_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                string caminhoGeoJson = Path.Combine(tempDir, "malha.geojson");
                string diretorioCache = Path.Combine(tempDir, "cache");
                File.WriteAllText(caminhoGeoJson, GeoJsonBase);

                // 1ª execução: gera o cache
                ResultadoCacheGeoJson primeira = GeradorCacheGeoJson.GarantirCache(
                    caminhoGeoJson,
                    diretorioCache,
                    blocosLinhas: 2,
                    blocosColunas: 2);

                Assert.IsFalse(primeira.CacheReutilizado);
                Assert.IsTrue(File.Exists(Path.Combine(diretorioCache, "mapa_info.json")));

                // Carrega via ChunkLoader + SpatialNearestNodeFinder
                var grafo = new Grafo();
                var loader = new ChunkLoader(grafo, diretorioCache);
                InformacoesMapa info = loader.ObterMetadados();

                Assert.AreEqual(3, info.TotalVertices);
                Assert.AreEqual(4, info.TotalArestas); // 2 segmentos bidirecionais

                var finder = new SpatialNearestNodeFinder(grafo, loader);
                Vertice? maisProximo = finder.FindNearest(new Coordenadas(-43.9400, -19.9200));
                Assert.IsNotNull(maisProximo);
                Assert.AreEqual(-19.9200, maisProximo.Latitude, 1e-6);
                Assert.AreEqual(-43.9400, maisProximo.Longitude, 1e-6);

                // 2ª execução sem alteração: reutiliza o cache
                ResultadoCacheGeoJson segunda = GeradorCacheGeoJson.GarantirCache(
                    caminhoGeoJson,
                    diretorioCache,
                    blocosLinhas: 2,
                    blocosColunas: 2);

                Assert.IsTrue(segunda.CacheReutilizado);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
        }

        [TestMethod]
        public void GarantirCache_RegeneraQuandoArquivoGeoJsonModificado()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"calculon_test_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                string caminhoGeoJson = Path.Combine(tempDir, "malha.geojson");
                string diretorioCache = Path.Combine(tempDir, "cache");
                File.WriteAllText(caminhoGeoJson, GeoJsonBase);

                GeradorCacheGeoJson.GarantirCache(caminhoGeoJson, diretorioCache, blocosLinhas: 2, blocosColunas: 2);

                // Modifica o arquivo fonte
                File.WriteAllText(caminhoGeoJson, GeoJsonModificado);
                File.SetLastWriteTimeUtc(caminhoGeoJson, DateTime.UtcNow.AddSeconds(5));

                ResultadoCacheGeoJson segunda = GeradorCacheGeoJson.GarantirCache(
                    caminhoGeoJson,
                    diretorioCache,
                    blocosLinhas: 2,
                    blocosColunas: 2);

                Assert.IsFalse(segunda.CacheReutilizado);

                var loader = new ChunkLoader(new Grafo(), diretorioCache);
                InformacoesMapa info = loader.ObterMetadados();
                Assert.AreEqual(4, info.TotalVertices);
                Assert.AreEqual(6, info.TotalArestas);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
        }

        [TestMethod]
        public void GarantirCache_LancaExcecaoQuandoArquivoNaoExiste()
        {
            string caminhoInexistente = Path.Combine(Path.GetTempPath(), $"inexistente_{Guid.NewGuid():N}.geojson");
            string diretorioCache = Path.Combine(Path.GetTempPath(), $"cache_{Guid.NewGuid():N}");

            Assert.ThrowsException<ArquivoGeoJsonNaoEncontradoException>(() =>
                GeradorCacheGeoJson.GarantirCache(caminhoInexistente, diretorioCache));
        }
    }
}
