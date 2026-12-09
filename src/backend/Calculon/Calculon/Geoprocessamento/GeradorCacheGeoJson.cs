using System.Text.Json;
using System.Text.Json.Serialization;
using Calculon.Core;
using Calculon.Parsing;

namespace Calculon.Geoprocessamento
{
    /// <summary>
    /// Converte um arquivo GeoJSON em cache de chunks (<c>mapa_info.json</c> e <c>chunk_{linha}_{coluna}.json</c>)
    /// compatível com o <see cref="ChunkLoader"/>, com invalidação automática baseada em metadados do arquivo fonte.
    /// </summary>
    public static class GeradorCacheGeoJson
    {
        private const string NomeArquivoMapaInfo = "mapa_info.json";
        private const string NomeArquivoMetaCache = ".geojson_cache_meta.json";
        private const double PaddingBoundingBoxDegenerada = 1e-5;

        private static readonly JsonSerializerOptions OpcoesJson = new()
        {
            WriteIndented = false
        };

        /// <summary>
        /// Garante que o diretório de cache contenha os chunks atualizados para o arquivo GeoJSON informado.
        /// Reutiliza o cache existente caso o arquivo fonte não tenha sido modificado.
        /// </summary>
        public static ResultadoCacheGeoJson GarantirCache(
            string caminhoGeoJson,
            string diretorioCache,
            int blocosLinhas = 8,
            int blocosColunas = 8,
            bool modoEstrito = false)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(caminhoGeoJson);
            ArgumentException.ThrowIfNullOrWhiteSpace(diretorioCache);

            if (blocosLinhas <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(blocosLinhas), "A quantidade de linhas de blocos deve ser positiva.");
            }

            if (blocosColunas <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(blocosColunas), "A quantidade de colunas de blocos deve ser positiva.");
            }

            string caminhoAbsoluto = Path.GetFullPath(caminhoGeoJson);
            if (!File.Exists(caminhoAbsoluto))
            {
                throw new ArquivoGeoJsonNaoEncontradoException(caminhoAbsoluto);
            }

            var infoArquivo = new FileInfo(caminhoAbsoluto);
            var metaAtual = new CacheGeoJsonMetaDto
            {
                CaminhoArquivo = caminhoAbsoluto,
                TamanhoBytes = infoArquivo.Length,
                UltimaModificacaoUtcTicks = infoArquivo.LastWriteTimeUtc.Ticks,
                BlocosLinhas = blocosLinhas,
                BlocosColunas = blocosColunas
            };

            string caminhoMapaInfo = Path.Combine(diretorioCache, NomeArquivoMapaInfo);
            string caminhoMetaCache = Path.Combine(diretorioCache, NomeArquivoMetaCache);

            if (CacheEstaAtualizado(caminhoMapaInfo, caminhoMetaCache, metaAtual))
            {
                return new ResultadoCacheGeoJson(diretorioCache, CacheReutilizado: true, ErrosIgnorados: 0);
            }

            var parser = new GeoJsonParser(modoEstrito);
            Grafo grafo = parser.ParseArquivo(caminhoAbsoluto);

            if (grafo.TotalVertices == 0)
            {
                throw new InvalidOperationException(
                    $"O arquivo GeoJSON '{caminhoAbsoluto}' não produziu nenhum vértice válido para geração de chunks.");
            }

            Directory.CreateDirectory(diretorioCache);
            LimparArquivosCacheAntigos(diretorioCache);

            ExportarGrafoParaChunks(grafo, diretorioCache, blocosLinhas, blocosColunas);

            string metaJson = JsonSerializer.Serialize(metaAtual, OpcoesJson);
            File.WriteAllText(caminhoMetaCache, metaJson);

            return new ResultadoCacheGeoJson(
                diretorioCache,
                CacheReutilizado: false,
                ErrosIgnorados: parser.ErrosIgnorados.Count);
        }

        private static bool CacheEstaAtualizado(
            string caminhoMapaInfo,
            string caminhoMetaCache,
            CacheGeoJsonMetaDto metaEsperada)
        {
            if (!File.Exists(caminhoMapaInfo) || !File.Exists(caminhoMetaCache))
            {
                return false;
            }

            try
            {
                string json = File.ReadAllText(caminhoMetaCache);
                CacheGeoJsonMetaDto? metaSalva = JsonSerializer.Deserialize<CacheGeoJsonMetaDto>(json);
                if (metaSalva is null)
                {
                    return false;
                }

                return string.Equals(metaSalva.CaminhoArquivo, metaEsperada.CaminhoArquivo, StringComparison.OrdinalIgnoreCase)
                    && metaSalva.TamanhoBytes == metaEsperada.TamanhoBytes
                    && metaSalva.UltimaModificacaoUtcTicks == metaEsperada.UltimaModificacaoUtcTicks
                    && metaSalva.BlocosLinhas == metaEsperada.BlocosLinhas
                    && metaSalva.BlocosColunas == metaEsperada.BlocosColunas;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void LimparArquivosCacheAntigos(string diretorioCache)
        {
            string caminhoMapaInfo = Path.Combine(diretorioCache, NomeArquivoMapaInfo);
            if (File.Exists(caminhoMapaInfo))
            {
                File.Delete(caminhoMapaInfo);
            }

            string caminhoMetaCache = Path.Combine(diretorioCache, NomeArquivoMetaCache);
            if (File.Exists(caminhoMetaCache))
            {
                File.Delete(caminhoMetaCache);
            }

            foreach (string arquivoChunk in Directory.EnumerateFiles(diretorioCache, "chunk_*.json"))
            {
                File.Delete(arquivoChunk);
            }
        }

        private static void ExportarGrafoParaChunks(
            Grafo grafo,
            string diretorioCache,
            int blocosLinhas,
            int blocosColunas)
        {
            List<Vertice> vertices = grafo.ObterVertices();
            List<Aresta> arestas = grafo.ObterArestas();

            double minLat = double.PositiveInfinity;
            double maxLat = double.NegativeInfinity;
            double minLong = double.PositiveInfinity;
            double maxLong = double.NegativeInfinity;

            foreach (Vertice v in vertices)
            {
                if (v.Latitude < minLat) minLat = v.Latitude;
                if (v.Latitude > maxLat) maxLat = v.Latitude;
                if (v.Longitude < minLong) minLong = v.Longitude;
                if (v.Longitude > maxLong) maxLong = v.Longitude;
            }

            if (maxLat <= minLat)
            {
                minLat -= PaddingBoundingBoxDegenerada;
                maxLat += PaddingBoundingBoxDegenerada;
            }

            if (maxLong <= minLong)
            {
                minLong -= PaddingBoundingBoxDegenerada;
                maxLong += PaddingBoundingBoxDegenerada;
            }

            double alturaCelulaLat = (maxLat - minLat) / blocosLinhas;
            double larguraCelulaLong = (maxLong - minLong) / blocosColunas;

            var blocoPorVerticeId = new Dictionary<long, (int Linha, int Coluna)>(vertices.Count);
            var verticesPorBloco = new Dictionary<(int Linha, int Coluna), Dictionary<long, Vertice>>();
            var arestasPorBloco = new Dictionary<(int Linha, int Coluna), List<Aresta>>();

            foreach (Vertice v in vertices)
            {
                int linha = Math.Clamp((int)Math.Floor((v.Latitude - minLat) / alturaCelulaLat), 0, blocosLinhas - 1);
                int coluna = Math.Clamp((int)Math.Floor((v.Longitude - minLong) / larguraCelulaLong), 0, blocosColunas - 1);
                var bloco = (linha, coluna);

                blocoPorVerticeId[v.Id] = bloco;

                if (!verticesPorBloco.TryGetValue(bloco, out Dictionary<long, Vertice>? dictVertices))
                {
                    dictVertices = new Dictionary<long, Vertice>();
                    verticesPorBloco[bloco] = dictVertices;
                }

                dictVertices.TryAdd(v.Id, v);
            }

            foreach (Aresta a in arestas)
            {
                if (!blocoPorVerticeId.TryGetValue(a.Origem.Id, out (int Linha, int Coluna) blocoOrigem))
                {
                    continue;
                }

                if (!verticesPorBloco.TryGetValue(blocoOrigem, out Dictionary<long, Vertice>? dictVertices))
                {
                    dictVertices = new Dictionary<long, Vertice>();
                    verticesPorBloco[blocoOrigem] = dictVertices;
                }

                // Inclui o vértice de destino quando a aresta cruza a fronteira entre blocos.
                dictVertices.TryAdd(a.Destino.Id, a.Destino);

                if (!arestasPorBloco.TryGetValue(blocoOrigem, out List<Aresta>? listaArestas))
                {
                    listaArestas = new List<Aresta>();
                    arestasPorBloco[blocoOrigem] = listaArestas;
                }

                listaArestas.Add(a);
            }

            var mapaInfo = new MapaInfoJsonDto
            {
                TotalVertices = vertices.Count,
                TotalArestas = arestas.Count,
                BoundingBox = new BoundingBoxJsonDto
                {
                    MinLat = minLat,
                    MaxLat = maxLat,
                    MinLong = minLong,
                    MaxLong = maxLong
                },
                Linhas = blocosLinhas,
                Colunas = blocosColunas,
                AlturaCelulaLat = alturaCelulaLat,
                LarguraCelulaLong = larguraCelulaLong
            };

            string mapaInfoJson = JsonSerializer.Serialize(mapaInfo, OpcoesJson);
            File.WriteAllText(Path.Combine(diretorioCache, NomeArquivoMapaInfo), mapaInfoJson);

            foreach (var (bloco, dictVertices) in verticesPorBloco)
            {
                arestasPorBloco.TryGetValue(bloco, out List<Aresta>? listaArestas);

                var chunkDto = new ChunkJsonDto
                {
                    Linha = bloco.Linha,
                    Coluna = bloco.Coluna,
                    Vertices = dictVertices.Values
                        .Select(v => new VerticeJsonDto
                        {
                            Id = v.Id,
                            Latitude = v.Latitude,
                            Longitude = v.Longitude
                        })
                        .ToList(),
                    Arestas = listaArestas is null
                        ? new List<ArestaJsonDto>()
                        : listaArestas
                            .Select(a => new ArestaJsonDto
                            {
                                OrigemId = a.Origem.Id,
                                DestinoId = a.Destino.Id,
                                Distancia = a.Distancia,
                                Tempo = a.Tempo,
                                VelocidadeMaxima = a.VelocidadeMaxima,
                                TipoVia = a.TipoVia,
                                QuantidadeFaixas = a.QuantidadeFaixas
                            })
                            .ToList()
                };

                string caminhoChunk = Path.Combine(diretorioCache, $"chunk_{bloco.Linha}_{bloco.Coluna}.json");
                File.WriteAllText(caminhoChunk, JsonSerializer.Serialize(chunkDto, OpcoesJson));
            }
        }

        private sealed record CacheGeoJsonMetaDto
        {
            [JsonPropertyName("caminhoArquivo")]
            public string CaminhoArquivo { get; init; } = string.Empty;

            [JsonPropertyName("tamanhoBytes")]
            public long TamanhoBytes { get; init; }

            [JsonPropertyName("ultimaModificacaoUtcTicks")]
            public long UltimaModificacaoUtcTicks { get; init; }

            [JsonPropertyName("blocosLinhas")]
            public int BlocosLinhas { get; init; }

            [JsonPropertyName("blocosColunas")]
            public int BlocosColunas { get; init; }
        }
    }

    /// <summary>
    /// Resultado da preparação do cache de chunks a partir de um arquivo GeoJSON.
    /// </summary>
    public sealed record ResultadoCacheGeoJson(
        string DiretorioChunks,
        bool CacheReutilizado,
        int ErrosIgnorados);
}
