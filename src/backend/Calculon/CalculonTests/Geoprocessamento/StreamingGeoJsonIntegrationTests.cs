using System.Globalization;
using System.Text;
using Calculon.Algoritmos;
using Calculon.Core;
using Calculon.Geoprocessamento;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Calculon.Geoprocessamento.Tests
{
    [TestClass]
    public class StreamingGeoJsonIntegrationTests
    {
        [TestMethod]
        public void PipelineStreaming_MalhaSintetica200MilFeatures_MantemMemoriaLimitadaTotaisExatosERotaValida()
        {
            const int linhasGrade = 250;
            const int colunasGrade = 250;
            const int featuresRuido = 75_500;
            const double latInicial = -20.0;
            const double lonInicial = -44.0;
            const double passo = 0.0005; // ~55 metros por segmento

            long verticesEsperados = (long)linhasGrade * colunasGrade; // 62.500
            long segmentosHorizontais = (long)linhasGrade * (colunasGrade - 1); // 62.250
            long segmentosVerticais = (long)(linhasGrade - 1) * colunasGrade; // 62.250
            long arestasEsperadas = (segmentosHorizontais + segmentosVerticais) * 2; // 249.000 (mão dupla)

            string tempDir = Path.Combine(Path.GetTempPath(), $"calculon_stream_bench_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                string caminhoGeoJson = Path.Combine(tempDir, "malha_200k.geojson");
                string diretorioCache = Path.Combine(tempDir, "cache");

                // Gera o GeoJSON sintético (~200.000 features) em streaming direto para disco
                using (var writer = new StreamWriter(caminhoGeoJson, append: false, Encoding.UTF8, bufferSize: 64 * 1024))
                {
                    writer.Write("{\"type\":\"FeatureCollection\",\"features\":[");
                    bool primeiro = true;
                    int ruidoRestante = featuresRuido;

                    void EscreverFeature(string highway, double lon1, double lat1, double lon2, double lat2)
                    {
                        if (!primeiro)
                        {
                            writer.Write(',');
                        }
                        primeiro = false;

                        writer.Write("{\"type\":\"Feature\",\"properties\":{\"highway\":\"");
                        writer.Write(highway);
                        writer.Write("\",\"maxspeed\":\"50\",\"oneway\":\"no\",\"lanes\":\"2\"},\"geometry\":{\"type\":\"LineString\",\"coordinates\":[[");
                        writer.Write(lon1.ToString("F6", CultureInfo.InvariantCulture));
                        writer.Write(',');
                        writer.Write(lat1.ToString("F6", CultureInfo.InvariantCulture));
                        writer.Write("],[");
                        writer.Write(lon2.ToString("F6", CultureInfo.InvariantCulture));
                        writer.Write(',');
                        writer.Write(lat2.ToString("F6", CultureInfo.InvariantCulture));
                        writer.Write("]]}}");
                    }

                    for (int r = 0; r < linhasGrade; r++)
                    {
                        double lat = latInicial + r * passo;
                        for (int c = 0; c < colunasGrade - 1; c++)
                        {
                            double lon1 = lonInicial + c * passo;
                            double lon2 = lonInicial + (c + 1) * passo;
                            EscreverFeature("residential", lon1, lat, lon2, lat);

                            if (ruidoRestante > 0)
                            {
                                EscreverFeature("footway", lon1, lat, lon2, lat);
                                ruidoRestante--;
                            }
                        }
                    }

                    for (int r = 0; r < linhasGrade - 1; r++)
                    {
                        double lat1 = latInicial + r * passo;
                        double lat2 = latInicial + (r + 1) * passo;
                        for (int c = 0; c < colunasGrade; c++)
                        {
                            double lon = lonInicial + c * passo;
                            EscreverFeature("secondary", lon, lat1, lon, lat2);

                            if (ruidoRestante > 0)
                            {
                                EscreverFeature("cycleway", lon, lat1, lon, lat2);
                                ruidoRestante--;
                            }
                        }
                    }

                    writer.Write("]}");
                }

                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                long memoriaAntesBytes = GC.GetTotalMemory(forceFullCollection: true);

                // Usa grade 16x16 (256 chunks > limite de 128 handles abertos) para exercitar o pool LRU de staging
                ResultadoCacheGeoJson resultado = GeradorCacheGeoJson.GarantirCache(
                    caminhoGeoJson,
                    diretorioCache,
                    blocosLinhas: 16,
                    blocosColunas: 16,
                    modoEstrito: true);

                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                long memoriaDepoisBytes = GC.GetTotalMemory(forceFullCollection: true);
                long deltaMemoriaBytes = Math.Max(0, memoriaDepoisBytes - memoriaAntesBytes);

                Assert.IsFalse(resultado.CacheReutilizado);
                Assert.AreEqual(0, resultado.ErrosIgnorados);
                Assert.IsFalse(Directory.Exists(Path.Combine(diretorioCache, ".staging")));

                // Memória retida após geração deve permanecer estritamente limitada (< 64 MB)
                Assert.IsTrue(
                    deltaMemoriaBytes < 64L * 1024 * 1024,
                    $"Delta de memória gerenciada excedeu o limite esperado: {deltaMemoriaBytes / (1024.0 * 1024.0):F2} MB.");

                // Valida totais em mapa_info.json e consulta de rota via ChunkLoader + Dijkstra
                var grafo = new Grafo();
                var loader = new ChunkLoader(grafo, diretorioCache);
                InformacoesMapa info = loader.ObterMetadados();

                Assert.AreEqual(verticesEsperados, info.TotalVertices);
                Assert.AreEqual(arestasEsperadas, info.TotalArestas);

                // Origem no bloco (2, 2) e destino no bloco (4, 4) — cruza múltiplos chunks
                var origemCoord = new Coordenadas(
                    Longitude: lonInicial + 35 * passo,
                    Latitude: latInicial + 35 * passo);
                var destinoCoord = new Coordenadas(
                    Longitude: lonInicial + 65 * passo,
                    Latitude: latInicial + 65 * passo);

                loader.EnsureRegionLoaded(new[] { origemCoord, destinoCoord }, margemBlocos: 1);

                var finder = new SpatialNearestNodeFinder(grafo, loader);
                Vertice? origem = finder.FindNearest(origemCoord);
                Vertice? destino = finder.FindNearest(destinoCoord);

                Assert.IsNotNull(origem);
                Assert.IsNotNull(destino);
                Assert.AreNotEqual(origem.Id, destino.Id);

                var dijkstra = new DijkstraSolver(ETipoPeso.Distancia, destino.Id);
                var caminho = (ResultadoCaminhoMinimo)dijkstra.Executar(grafo, origem.Id);

                Assert.IsTrue(caminho.DistanciaAte(destino.Id) > 0.0);
                Assert.IsTrue(caminho.DistanciaAte(destino.Id) < double.PositiveInfinity);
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
