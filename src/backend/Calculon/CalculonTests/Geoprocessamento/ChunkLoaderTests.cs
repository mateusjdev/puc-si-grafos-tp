using Calculon.Algoritmos;
using Calculon.Core;
using Calculon.Geoprocessamento;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Calculon.Geoprocessamento.Tests
{
    [TestClass]
    public class ChunkLoaderTests
    {
        [TestMethod]
        public void EnsureLoaded_CarregaApenasChunkCorrespondenteNoCentroDeBh()
        {
            using BhPlanarGridTestGenerator.GeneratedBhGrid grid = BhPlanarGridTestGenerator.Gerar();
            var grafo = new Grafo();
            var loader = new ChunkLoader(grafo, grid.Diretorio);

            var centroBh = new Coordenadas(Longitude: -43.9378, Latitude: -19.9208);
            (int Linha, int Coluna) blocoEsperado = grid.ResolverBlocoEsperado(centroBh);

            loader.EnsureLoaded(centroBh);

            Assert.AreEqual(1, loader.BlocosCarregados.Count);
            Assert.IsTrue(loader.BlocosCarregados.Contains(blocoEsperado));
            Assert.AreEqual(
                grid.VerticesPorBloco[blocoEsperado].Count,
                grafo.ObterVertices().Count);
            Assert.AreEqual(
                grid.ArestasPorBloco[blocoEsperado].Count,
                grafo.ObterArestas().Count);
        }

        [TestMethod]
        public void CarregamentoRepetido_MantemIdempotenciaDeVerticesEArestas()
        {
            using BhPlanarGridTestGenerator.GeneratedBhGrid grid = BhPlanarGridTestGenerator.Gerar();
            var grafo = new Grafo();
            var loader = new ChunkLoader(grafo, grid.Diretorio);

            var ponto = new Coordenadas(Longitude: -43.9378, Latitude: -19.9208);
            (int Linha, int Coluna) bloco = grid.ResolverBlocoEsperado(ponto);

            loader.EnsureLoaded(ponto);
            int verticesIniciais = grafo.ObterVertices().Count;
            int arestasIniciais = grafo.ObterArestas().Count;

            loader.EnsureLoaded(ponto);
            loader.Carregar(bloco, grafo);
            loader.Carregar(bloco, grafo);

            Assert.AreEqual(1, loader.BlocosCarregados.Count);
            Assert.AreEqual(verticesIniciais, grafo.ObterVertices().Count);
            Assert.AreEqual(arestasIniciais, grafo.ObterArestas().Count);
        }

        [TestMethod]
        public void ChunksAdjacentes_NaoDuplicamVerticesNaFronteiraEMantemNavegabilidade()
        {
            using BhPlanarGridTestGenerator.GeneratedBhGrid grid = BhPlanarGridTestGenerator.Gerar();
            var grafo = new Grafo();
            var loader = new ChunkLoader(grafo, grid.Diretorio);

            var blocoOeste = (Linha: 1, Coluna: 1);
            var blocoLeste = (Linha: 1, Coluna: 2);

            loader.Carregar(blocoOeste, grafo);
            loader.Carregar(blocoLeste, grafo);

            List<Vertice> vertices = grafo.ObterVertices();
            int idsDistintos = vertices.Select(v => v.Id).Distinct().Count();

            var esperadoIdsUnicos = grid.VerticesPorBloco[blocoOeste].Keys
                .Union(grid.VerticesPorBloco[blocoLeste].Keys)
                .Count();

            Assert.AreEqual(vertices.Count, idsDistintos);
            Assert.AreEqual(esperadoIdsUnicos, vertices.Count);

            // Recarregar em um novo ChunkLoader sobre o mesmo Grafo não deve duplicar arestas de fronteira.
            var segundoLoader = new ChunkLoader(grafo, grid.Diretorio);
            int arestasAntes = grafo.ObterArestas().Count;
            segundoLoader.Carregar(blocoOeste, grafo);
            segundoLoader.Carregar(blocoLeste, grafo);
            Assert.AreEqual(arestasAntes, grafo.ObterArestas().Count);

            // Valida navegabilidade cruzando a fronteira de blocoOeste -> blocoLeste.
            BhPlanarGridTestGenerator.ArestaGerada arestaFronteira = grid.ArestasPorBloco[blocoOeste]
                .First(e => grid.BlocoPorVerticeId[e.DestinoId] == blocoLeste);

            var dfs = new DfsConectividade(arestaFronteira.DestinoId);
            var resultadoDfs = (ResultadoConectividade)dfs.Executar(grafo, arestaFronteira.OrigemId);
            Assert.IsTrue(resultadoDfs.Conectado);

            var dijkstra = new DijkstraSolver(ETipoPeso.Tempo, arestaFronteira.DestinoId);
            var resultadoDijkstra = (ResultadoCaminhoMinimo)dijkstra.Executar(grafo, arestaFronteira.OrigemId);
            Assert.AreEqual(arestaFronteira.Tempo, resultadoDijkstra.DistanciaAte(arestaFronteira.DestinoId), 1e-6);
        }

        [TestMethod]
        public void EnsureRegionLoaded_CarregaSubmatrizDelimitadoraMaisMargemDeUmBloco()
        {
            using BhPlanarGridTestGenerator.GeneratedBhGrid grid = BhPlanarGridTestGenerator.Gerar();
            var grafo = new Grafo();
            var loader = new ChunkLoader(grafo, grid.Diretorio);

            var ponto1 = new Coordenadas(Longitude: -43.9378, Latitude: -19.9208);
            var ponto2 = new Coordenadas(Longitude: -43.9265, Latitude: -19.9321);

            loader.EnsureRegionLoaded(new[] { ponto1, ponto2 }, margemBlocos: 1);

            (int l1, int c1) = grid.ResolverBlocoEsperado(ponto1);
            (int l2, int c2) = grid.ResolverBlocoEsperado(ponto2);

            int lMin = Math.Max(0, Math.Min(l1, l2) - 1);
            int lMax = Math.Min(grid.BlocosLinhas - 1, Math.Max(l1, l2) + 1);
            int cMin = Math.Max(0, Math.Min(c1, c2) - 1);
            int cMax = Math.Min(grid.BlocosColunas - 1, Math.Max(c1, c2) + 1);

            int totalEsperado = (lMax - lMin + 1) * (cMax - cMin + 1);
            Assert.AreEqual(totalEsperado, loader.BlocosCarregados.Count);

            for (int l = lMin; l <= lMax; l++)
            {
                for (int c = cMin; c <= cMax; c++)
                {
                    Assert.IsTrue(
                        loader.BlocosCarregados.Contains((l, c)),
                        $"Bloco ({l}, {c}) deveria ter sido carregado.");
                }
            }
        }

        [TestMethod]
        public void EnsureRegionLoaded_PontosEmBlocosDistantes_CarregaTodosOsBlocosIntermediariosEMargem()
        {
            // Usa grade 6x6 de chunks para garantir margem sem saturar toda a matriz nas bordas.
            using BhPlanarGridTestGenerator.GeneratedBhGrid grid = BhPlanarGridTestGenerator.Gerar(
                numLinhas: 24,
                numColunas: 24,
                blocosLinhas: 6,
                blocosColunas: 6);
            var grafo = new Grafo();
            var loader = new ChunkLoader(grafo, grid.Diretorio);

            // Centro aproximado do bloco (1, 1) e do bloco (3, 4)
            var sulOeste = new Coordenadas(Longitude: -43.998, Latitude: -19.963);
            var norteLeste = new Coordenadas(Longitude: -43.906, Latitude: -19.895);

            loader.EnsureRegionLoaded(new[] { sulOeste, norteLeste }, margemBlocos: 1);

            (int l1, int c1) = grid.ResolverBlocoEsperado(sulOeste);
            (int l2, int c2) = grid.ResolverBlocoEsperado(norteLeste);

            Assert.AreNotEqual(l1, l2);
            Assert.AreNotEqual(c1, c2);

            int lMin = Math.Max(0, Math.Min(l1, l2) - 1);
            int lMax = Math.Min(grid.BlocosLinhas - 1, Math.Max(l1, l2) + 1);
            int cMin = Math.Max(0, Math.Min(c1, c2) - 1);
            int cMax = Math.Min(grid.BlocosColunas - 1, Math.Max(c1, c2) + 1);

            Assert.AreEqual((lMax - lMin + 1) * (cMax - cMin + 1), loader.BlocosCarregados.Count);
        }

        [TestMethod]
        public void ObterMetadados_RetornaTotaisEBoundingBoxDeMapaInfo()
        {
            using BhPlanarGridTestGenerator.GeneratedBhGrid grid = BhPlanarGridTestGenerator.Gerar();
            var loader = new ChunkLoader(new Grafo(), grid.Diretorio);

            InformacoesMapa info = loader.ObterMetadados();

            Assert.AreEqual(grid.TotalVertices, info.TotalVertices);
            Assert.AreEqual(grid.TotalArestas, info.TotalArestas);
            Assert.AreEqual(BhPlanarGridTestGenerator.BoundingBoxBh, info.BoundingBox);
        }

        [TestMethod]
        public void CasosDeBorda_ChunkAusenteEClampDeLimiteEValidacaoForaDaBoundingBox()
        {
            using BhPlanarGridTestGenerator.GeneratedBhGrid grid = BhPlanarGridTestGenerator.Gerar();
            File.Delete(Path.Combine(grid.Diretorio, "chunk_0_0.json"));

            var grafo = new Grafo();
            var loader = new ChunkLoader(grafo, grid.Diretorio);

            // Arquivo ausente deve registrar bloco como verificado sem lançar erro.
            loader.Carregar((0, 0), grafo);
            Assert.IsTrue(loader.BlocosCarregados.Contains((0, 0)));
            Assert.AreEqual(0, grafo.ObterVertices().Count);

            // Coordenada exatamente em maxLat/maxLong deve fazer clamp para o último bloco (3, 3).
            loader.EnsureLoaded(new Coordenadas(
                BhPlanarGridTestGenerator.BoundingBoxBh.MaxLong,
                BhPlanarGridTestGenerator.BoundingBoxBh.MaxLat));
            Assert.IsTrue(loader.BlocosCarregados.Contains((3, 3)));

            // Coordenada fora da boundingBox deve lançar ArgumentOutOfRangeException.
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                loader.EnsureLoaded(new Coordenadas(-45.0, -19.9)));

            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                loader.EnsureRegionLoaded(new[] { new Coordenadas(-43.9, -21.0) }));
        }

        [TestMethod]
        public void FormatoBinario_CarregaIdempotentementePreservaAtributosFronteiraECelulaAusente()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"calculon_bin_loader_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                const string mapaInfoJson = """
                {
                  "totalVertices": 3,
                  "totalArestas": 2,
                  "boundingBox": {
                    "minLat": -20.0,
                    "maxLat": -19.0,
                    "minLong": -44.0,
                    "maxLong": -43.0
                  },
                  "linhas": 2,
                  "colunas": 2,
                  "alturaCelulaLat": 0.5,
                  "larguraCelulaLong": 0.5,
                  "formato": "bin",
                  "versaoFormato": 1
                }
                """;
                File.WriteAllText(Path.Combine(tempDir, "mapa_info.json"), mapaInfoJson);

                // Chunk (0, 0) contém vértice 1 e vértice de fronteira 2 (que pertence ao chunk (0, 1))
                ChunkBinarioCodec.EscreverArquivo(
                    Path.Combine(tempDir, "chunk_0_0.bin"),
                    linha: 0,
                    coluna: 0,
                    vertices: new[]
                    {
                        new VerticeChunkBinario(10L, -19.8, -43.8),
                        new VerticeChunkBinario(20L, -19.8, -43.2)
                    },
                    arestas: new[]
                    {
                        new ArestaChunkBinario(10L, 20L, 500.0, 30.0, 60.0, 2, "primary")
                    });

                // Chunk (0, 1) contém vértice 2 e vértice 3
                ChunkBinarioCodec.EscreverArquivo(
                    Path.Combine(tempDir, "chunk_0_1.bin"),
                    linha: 0,
                    coluna: 1,
                    vertices: new[]
                    {
                        new VerticeChunkBinario(20L, -19.8, -43.2),
                        new VerticeChunkBinario(30L, -19.7, -43.1)
                    },
                    arestas: new[]
                    {
                        new ArestaChunkBinario(20L, 30L, 300.0, 36.0, 30.0, 1, "residential")
                    });

                var grafo = new Grafo();
                var loader = new ChunkLoader(grafo, tempDir);

                // Carrega (0, 0) e (0, 1)
                loader.Carregar((0, 0), grafo);
                loader.Carregar((0, 1), grafo);

                Assert.AreEqual(3, grafo.ObterVertices().Count);
                Assert.AreEqual(2, grafo.ObterArestas().Count);

                Aresta aresta1 = grafo.ObterVizinhos(10L).Single();
                Assert.AreEqual(20L, aresta1.Destino.Id);
                Assert.AreEqual(500.0, aresta1.Distancia, 1e-6);
                Assert.AreEqual(30.0, aresta1.Tempo, 1e-6);
                Assert.AreEqual(500.0 / 30.0, aresta1.VelocidadeMaxima, 1e-6);
                Assert.AreEqual("primary", aresta1.TipoVia);
                Assert.AreEqual(2, aresta1.QuantidadeFaixas);

                // Recarregamento idempotente com outro ChunkLoader no mesmo grafo não duplica vértices nem arestas
                var segundoLoader = new ChunkLoader(grafo, tempDir);
                segundoLoader.Carregar((0, 0), grafo);
                segundoLoader.Carregar((0, 1), grafo);
                Assert.AreEqual(3, grafo.ObterVertices().Count);
                Assert.AreEqual(2, grafo.ObterArestas().Count);

                // Célula ausente (1, 1) é marcada como carregada sem erro
                loader.Carregar((1, 1), grafo);
                Assert.IsTrue(loader.BlocosCarregados.Contains((1, 1)));
                Assert.AreEqual(3, grafo.ObterVertices().Count);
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
