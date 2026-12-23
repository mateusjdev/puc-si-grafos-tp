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

        [TestMethod]
        public void GarantirCache_InvalidaQuandoGradeOuFormatoMudaELimpaArquivosAntigosEStaging()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"calculon_test_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                string caminhoGeoJson = Path.Combine(tempDir, "malha.geojson");
                string diretorioCache = Path.Combine(tempDir, "cache");
                File.WriteAllText(caminhoGeoJson, GeoJsonBase);

                // Gera cache inicial 2x2
                ResultadoCacheGeoJson primeira = GeradorCacheGeoJson.GarantirCache(
                    caminhoGeoJson,
                    diretorioCache,
                    blocosLinhas: 2,
                    blocosColunas: 2);

                Assert.IsFalse(primeira.CacheReutilizado);
                Assert.IsFalse(Directory.Exists(Path.Combine(diretorioCache, ".staging")));
                Assert.IsTrue(Directory.EnumerateFiles(diretorioCache, "chunk_*.bin").Any());

                // Simula lixo legado (.json e .staging/) no diretório de cache
                string arquivoJsonLegado = Path.Combine(diretorioCache, "chunk_9_9.json");
                File.WriteAllText(arquivoJsonLegado, "{}");
                string stagingResiduo = Path.Combine(diretorioCache, ".staging");
                Directory.CreateDirectory(stagingResiduo);
                File.WriteAllText(Path.Combine(stagingResiduo, "chunk_0_0.stg"), "lixo");

                // Alteração de grade (3x3) deve invalidar cache e limpar .json/.bin/.staging antigos
                ResultadoCacheGeoJson novaGrade = GeradorCacheGeoJson.GarantirCache(
                    caminhoGeoJson,
                    diretorioCache,
                    blocosLinhas: 3,
                    blocosColunas: 3);

                Assert.IsFalse(novaGrade.CacheReutilizado);
                Assert.IsFalse(File.Exists(arquivoJsonLegado));
                Assert.IsFalse(Directory.Exists(stagingResiduo));

                // Alteração de versão de formato em .geojson_cache_meta.json deve invalidar o cache
                string caminhoMeta = Path.Combine(diretorioCache, ".geojson_cache_meta.json");
                string metaAlterado = File.ReadAllText(caminhoMeta).Replace("\"versaoFormato\":1", "\"versaoFormato\":0");
                File.WriteAllText(caminhoMeta, metaAlterado);

                ResultadoCacheGeoJson aposMudancaFormato = GeradorCacheGeoJson.GarantirCache(
                    caminhoGeoJson,
                    diretorioCache,
                    blocosLinhas: 3,
                    blocosColunas: 3);

                Assert.IsFalse(aposMudancaFormato.CacheReutilizado);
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
        public void GarantirCache_MalhaSemViasTrafegaveis_FalhaSemSobrescreverCacheExistente()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"calculon_test_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                string caminhoValido = Path.Combine(tempDir, "valido.geojson");
                string caminhoSemVias = Path.Combine(tempDir, "sem_vias.geojson");
                string diretorioCache = Path.Combine(tempDir, "cache");

                File.WriteAllText(caminhoValido, GeoJsonBase);
                File.WriteAllText(caminhoSemVias, """
                {
                  "type": "FeatureCollection",
                  "features": [
                    {
                      "type": "Feature",
                      "properties": { "highway": "footway" },
                      "geometry": { "type": "LineString", "coordinates": [[-43.94, -19.92], [-43.93, -19.92]] }
                    }
                  ]
                }
                """);

                // Cria cache válido primeiro
                GeradorCacheGeoJson.GarantirCache(caminhoValido, diretorioCache, blocosLinhas: 2, blocosColunas: 2);
                string mapaInfoAntes = File.ReadAllText(Path.Combine(diretorioCache, "mapa_info.json"));

                // Tentar sobrescrever com arquivo sem vias trafegáveis deve falhar antes de limpar o cache válido
                Assert.ThrowsException<InvalidOperationException>(() =>
                    GeradorCacheGeoJson.GarantirCache(caminhoSemVias, diretorioCache, blocosLinhas: 2, blocosColunas: 2));

                Assert.IsTrue(File.Exists(Path.Combine(diretorioCache, "mapa_info.json")));
                Assert.AreEqual(mapaInfoAntes, File.ReadAllText(Path.Combine(diretorioCache, "mapa_info.json")));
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
        public void GarantirCache_ModoResilienteIgnoraFeatureInvalidaEModoEstritoAborta()
        {
            const string geoJsonComErro = """
            {
              "type": "FeatureCollection",
              "features": [
                {
                  "id": "valida",
                  "type": "Feature",
                  "properties": { "highway": "primary", "maxspeed": "60" },
                  "geometry": {
                    "type": "LineString",
                    "coordinates": [[-43.9400, -19.9200], [-43.9350, -19.9200]]
                  }
                },
                {
                  "id": "geometria_invalida",
                  "type": "Feature",
                  "properties": { "highway": "residential" },
                  "geometry": {
                    "type": "Point",
                    "coordinates": [-43.9350, -19.9150]
                  }
                }
              ]
            }
            """;

            string tempDir = Path.Combine(Path.GetTempPath(), $"calculon_test_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                string caminhoGeoJson = Path.Combine(tempDir, "com_erro.geojson");
                string cacheResiliente = Path.Combine(tempDir, "cache_resiliente");
                string cacheEstrito = Path.Combine(tempDir, "cache_estrito");
                File.WriteAllText(caminhoGeoJson, geoJsonComErro);

                ResultadoCacheGeoJson resultado = GeradorCacheGeoJson.GarantirCache(
                    caminhoGeoJson,
                    cacheResiliente,
                    blocosLinhas: 2,
                    blocosColunas: 2,
                    modoEstrito: false);

                Assert.IsFalse(resultado.CacheReutilizado);
                Assert.AreEqual(1, resultado.ErrosIgnorados);

                Assert.ThrowsException<GeometriaInvalidaException>(() =>
                    GeradorCacheGeoJson.GarantirCache(
                        caminhoGeoJson,
                        cacheEstrito,
                        blocosLinhas: 2,
                        blocosColunas: 2,
                        modoEstrito: true));
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
        }
    }
}
