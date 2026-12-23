using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Calculon.Parsing;

namespace Calculon.Geoprocessamento
{
    /// <summary>
    /// Converte um arquivo GeoJSON em cache de chunks binários (<c>mapa_info.json</c> e <c>chunk_{linha}_{coluna}.bin</c>)
    /// compatível com o <see cref="ChunkLoader"/>, utilizando leitura streaming em duas passagens com memória limitada
    /// e invalidação automática baseada em metadados do arquivo fonte, grade e versão de formato.
    /// </summary>
    public static class GeradorCacheGeoJson
    {
        private const string NomeArquivoMapaInfo = "mapa_info.json";
        private const string NomeArquivoMetaCache = ".geojson_cache_meta.json";
        private const string NomeDiretorioStaging = ".staging";
        private const double PaddingBoundingBoxDegenerada = 1e-5;
        private const int MaxArquivosStagingAbertos = 128;

        private const byte TagRegistroVertice = 1;
        private const byte TagRegistroAresta = 2;

        private static readonly JsonSerializerOptions OpcoesJson = new()
        {
            WriteIndented = false
        };

        /// <summary>
        /// Garante que o diretório de cache contenha os chunks atualizados para o arquivo GeoJSON informado.
        /// Reutiliza o cache existente caso o arquivo fonte, a grade e a versão do formato não tenham sido modificados.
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
                BlocosColunas = blocosColunas,
                Formato = ChunkBinarioCodec.FormatoBinario,
                VersaoFormato = ChunkBinarioCodec.VersaoFormatoAtual
            };

            string caminhoMapaInfo = Path.Combine(diretorioCache, NomeArquivoMapaInfo);
            string caminhoMetaCache = Path.Combine(diretorioCache, NomeArquivoMetaCache);

            if (CacheEstaAtualizado(caminhoMapaInfo, caminhoMetaCache, metaAtual))
            {
                return new ResultadoCacheGeoJson(diretorioCache, CacheReutilizado: true, ErrosIgnorados: 0);
            }

            var leitorStreaming = new GeoJsonStreamingReader();
            var conversorAtributos = new ConversorAtributos();
            var conversorGeometria = new ConversorGeometria();

            // Passagem 1: varredura streaming para validar features trafegáveis e calcular a bounding box
            // antes de tocar ou limpar qualquer cache existente.
            ResultadoPassagem1 passagem1 = ExecutarPassagem1BoundingBox(
                caminhoAbsoluto,
                leitorStreaming,
                conversorAtributos,
                conversorGeometria,
                modoEstrito);

            if (!passagem1.EncontrouVertice)
            {
                throw new InvalidOperationException(
                    $"O arquivo GeoJSON '{caminhoAbsoluto}' não produziu nenhum vértice válido para geração de chunks.");
            }

            double minLat = passagem1.MinLat;
            double maxLat = passagem1.MaxLat;
            double minLong = passagem1.MinLong;
            double maxLong = passagem1.MaxLong;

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

            Directory.CreateDirectory(diretorioCache);
            LimparArquivosCacheAntigos(diretorioCache);

            string diretorioStaging = Path.Combine(diretorioCache, NomeDiretorioStaging);
            Directory.CreateDirectory(diretorioStaging);

            try
            {
                // Passagem 2: particionamento espacial streaming para arquivos binários temporários em .staging/
                HashSet<(int Linha, int Coluna)> blocosComDados = ExecutarPassagem2Particionamento(
                    caminhoAbsoluto,
                    diretorioStaging,
                    leitorStreaming,
                    conversorAtributos,
                    conversorGeometria,
                    minLat,
                    minLong,
                    alturaCelulaLat,
                    larguraCelulaLong,
                    blocosLinhas,
                    blocosColunas,
                    modoEstrito);

                // Passagem 3: deduplicação um chunk por vez, gravação de chunk_{r}_{c}.bin e limpeza de staging
                (long totalVertices, long totalArestas) = ExecutarPassagem3Finalizacao(
                    diretorioCache,
                    diretorioStaging,
                    blocosComDados,
                    minLat,
                    minLong,
                    alturaCelulaLat,
                    larguraCelulaLong,
                    blocosLinhas,
                    blocosColunas);

                var mapaInfo = new MapaInfoJsonDto
                {
                    TotalVertices = totalVertices,
                    TotalArestas = totalArestas,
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
                    LarguraCelulaLong = larguraCelulaLong,
                    Formato = ChunkBinarioCodec.FormatoBinario,
                    VersaoFormato = ChunkBinarioCodec.VersaoFormatoAtual
                };

                EscreverTextoAtomico(caminhoMapaInfo, JsonSerializer.Serialize(mapaInfo, OpcoesJson));
                EscreverTextoAtomico(caminhoMetaCache, JsonSerializer.Serialize(metaAtual, OpcoesJson));

                return new ResultadoCacheGeoJson(
                    diretorioCache,
                    CacheReutilizado: false,
                    ErrosIgnorados: passagem1.ErrosIgnorados);
            }
            finally
            {
                RemoverDiretorioStagingSeExistir(diretorioStaging);
            }
        }

        private static ResultadoPassagem1 ExecutarPassagem1BoundingBox(
            string caminhoAbsoluto,
            GeoJsonStreamingReader leitor,
            ConversorAtributos conversorAtributos,
            ConversorGeometria conversorGeometria,
            bool modoEstrito)
        {
            double minLat = double.PositiveInfinity;
            double maxLat = double.NegativeInfinity;
            double minLong = double.PositiveInfinity;
            double maxLong = double.NegativeInfinity;
            bool encontrouVertice = false;
            int errosIgnorados = 0;

            foreach (GeoJsonFeature? feature in leitor.LerArquivo(caminhoAbsoluto))
            {
                if (feature is null)
                {
                    var erroNulo = new FormatoGeoJsonInvalidoException(
                        "Encontrada feature nula na coleção GeoJSON.");
                    if (modoEstrito)
                    {
                        throw erroNulo;
                    }

                    errosIgnorados++;
                    continue;
                }

                if (!conversorAtributos.ViaTrafegavel(feature.Properties))
                {
                    continue;
                }

                try
                {
                    conversorGeometria.ValidarLineString(feature.Geometry, feature.Id);
                    conversorAtributos.Converter(feature.Properties, feature.Id, modoEstrito);

                    double[][] coordenadas = feature.Geometry!.Coordinates!;
                    if (!PossuiAoMenosDoisVerticesDistintos(coordenadas))
                    {
                        continue;
                    }

                    foreach (double[] ponto in coordenadas)
                    {
                        double lat = IdentificadorVerticeCoordenada.NormalizarCoordenada(ponto[1]);
                        double lon = IdentificadorVerticeCoordenada.NormalizarCoordenada(ponto[0]);

                        if (lat < minLat) minLat = lat;
                        if (lat > maxLat) maxLat = lat;
                        if (lon < minLong) minLong = lon;
                        if (lon > maxLong) maxLong = lon;
                        encontrouVertice = true;
                    }
                }
                catch (GeoJsonParseException)
                {
                    if (modoEstrito)
                    {
                        throw;
                    }

                    errosIgnorados++;
                }
            }

            return new ResultadoPassagem1(minLat, maxLat, minLong, maxLong, encontrouVertice, errosIgnorados);
        }

        private static HashSet<(int Linha, int Coluna)> ExecutarPassagem2Particionamento(
            string caminhoAbsoluto,
            string diretorioStaging,
            GeoJsonStreamingReader leitor,
            ConversorAtributos conversorAtributos,
            ConversorGeometria conversorGeometria,
            double minLat,
            double minLong,
            double alturaCelulaLat,
            double larguraCelulaLong,
            int blocosLinhas,
            int blocosColunas,
            bool modoEstrito)
        {
            using var pool = new StagingWriterPool(diretorioStaging, MaxArquivosStagingAbertos);

            foreach (GeoJsonFeature? feature in leitor.LerArquivo(caminhoAbsoluto))
            {
                if (feature is null)
                {
                    if (modoEstrito)
                    {
                        throw new FormatoGeoJsonInvalidoException("Encontrada feature nula na coleção GeoJSON.");
                    }

                    continue;
                }

                if (!conversorAtributos.ViaTrafegavel(feature.Properties))
                {
                    continue;
                }

                AtributosVia atributos;
                double[][] coordenadas;
                try
                {
                    conversorGeometria.ValidarLineString(feature.Geometry, feature.Id);
                    atributos = conversorAtributos.Converter(feature.Properties, feature.Id, modoEstrito);
                    coordenadas = feature.Geometry!.Coordinates!;
                }
                catch (GeoJsonParseException)
                {
                    if (modoEstrito)
                    {
                        throw;
                    }

                    continue;
                }

                if (!PossuiAoMenosDoisVerticesDistintos(coordenadas))
                {
                    continue;
                }

                double velocidadeEfetivaMs = atributos.VelocidadeMaxima / 3.6;
                int quantidadeFaixas = atributos.QuantidadeFaixas ?? -1;

                VerticeChunkBinario? anterior = null;
                (int Linha, int Coluna) blocoAnterior = default;

                for (int i = 0; i < coordenadas.Length; i++)
                {
                    double[] ponto = coordenadas[i];
                    double lonBruta = ponto[0];
                    double latBruta = ponto[1];

                    long id = IdentificadorVerticeCoordenada.GerarId(latBruta, lonBruta);
                    double lat = IdentificadorVerticeCoordenada.NormalizarCoordenada(latBruta);
                    double lon = IdentificadorVerticeCoordenada.NormalizarCoordenada(lonBruta);

                    var atual = new VerticeChunkBinario(id, lat, lon);
                    (int Linha, int Coluna) blocoAtual = ResolverBloco(
                        lat,
                        lon,
                        minLat,
                        minLong,
                        alturaCelulaLat,
                        larguraCelulaLong,
                        blocosLinhas,
                        blocosColunas);

                    // Garante que cada vértice esteja presente em seu bloco de origem (home cell).
                    EscreverVerticeStaging(pool.ObterWriter(blocoAtual), atual);

                    if (anterior.HasValue)
                    {
                        VerticeChunkBinario vOrigem = anterior.Value;
                        if (vOrigem.Id != atual.Id)
                        {
                            double distanciaMetros = CalculoGeodesico.CalcularDistanciaHaversineMetros(
                                vOrigem.Latitude,
                                vOrigem.Longitude,
                                atual.Latitude,
                                atual.Longitude);
                            double tempoSegundos = conversorGeometria.CalcularTempoSegundos(
                                distanciaMetros,
                                atributos.VelocidadeMaxima);
                            double velocidadeAresta = distanciaMetros > 0.0 && tempoSegundos > 0.0
                                ? distanciaMetros / tempoSegundos
                                : velocidadeEfetivaMs;

                            switch (atributos.Sentido)
                            {
                                case SentidoVia.MaoUnicaDireta:
                                    EscreverArestaNoBlocoOrigem(
                                        pool,
                                        blocoAnterior,
                                        vOrigem,
                                        atual,
                                        distanciaMetros,
                                        tempoSegundos,
                                        velocidadeAresta,
                                        quantidadeFaixas,
                                        atributos.TipoVia);
                                    break;

                                case SentidoVia.MaoUnicaReversa:
                                    EscreverArestaNoBlocoOrigem(
                                        pool,
                                        blocoAtual,
                                        atual,
                                        vOrigem,
                                        distanciaMetros,
                                        tempoSegundos,
                                        velocidadeAresta,
                                        quantidadeFaixas,
                                        atributos.TipoVia);
                                    break;

                                case SentidoVia.MaoDupla:
                                default:
                                    EscreverArestaNoBlocoOrigem(
                                        pool,
                                        blocoAnterior,
                                        vOrigem,
                                        atual,
                                        distanciaMetros,
                                        tempoSegundos,
                                        velocidadeAresta,
                                        quantidadeFaixas,
                                        atributos.TipoVia);
                                    EscreverArestaNoBlocoOrigem(
                                        pool,
                                        blocoAtual,
                                        atual,
                                        vOrigem,
                                        distanciaMetros,
                                        tempoSegundos,
                                        velocidadeAresta,
                                        quantidadeFaixas,
                                        atributos.TipoVia);
                                    break;
                            }
                        }
                    }

                    anterior = atual;
                    blocoAnterior = blocoAtual;
                }
            }

            return new HashSet<(int Linha, int Coluna)>(pool.BlocosComDados);
        }

        private static (long TotalVertices, long TotalArestas) ExecutarPassagem3Finalizacao(
            string diretorioCache,
            string diretorioStaging,
            HashSet<(int Linha, int Coluna)> blocosComDados,
            double minLat,
            double minLong,
            double alturaCelulaLat,
            double larguraCelulaLong,
            int blocosLinhas,
            int blocosColunas)
        {
            long totalVerticesGlobais = 0;
            long totalArestasGlobais = 0;

            foreach ((int Linha, int Coluna) bloco in blocosComDados)
            {
                string caminhoStaging = ObterCaminhoStaging(diretorioStaging, bloco);
                if (!File.Exists(caminhoStaging))
                {
                    continue;
                }

                var verticesChunk = new Dictionary<long, VerticeChunkBinario>();
                var arestasUnicas = new HashSet<ArestaChunkBinario>();

                using (var stream = new FileStream(
                    caminhoStaging,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    bufferSize: 64 * 1024,
                    FileOptions.SequentialScan))
                using (var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: false))
                {
                    while (stream.Position < stream.Length)
                    {
                        byte tag = reader.ReadByte();
                        if (tag == TagRegistroVertice)
                        {
                            long id = reader.ReadInt64();
                            double lat = reader.ReadDouble();
                            double lon = reader.ReadDouble();
                            verticesChunk.TryAdd(id, new VerticeChunkBinario(id, lat, lon));
                        }
                        else if (tag == TagRegistroAresta)
                        {
                            long origemId = reader.ReadInt64();
                            long destinoId = reader.ReadInt64();
                            double distancia = reader.ReadDouble();
                            double tempo = reader.ReadDouble();
                            double velocidadeMaxima = reader.ReadDouble();
                            int quantidadeFaixas = reader.ReadInt32();
                            string tipoVia = reader.ReadString();

                            arestasUnicas.Add(new ArestaChunkBinario(
                                origemId,
                                destinoId,
                                distancia,
                                tempo,
                                velocidadeMaxima,
                                quantidadeFaixas,
                                tipoVia));
                        }
                        else
                        {
                            throw new InvalidDataException(
                                $"Tag de registro desconhecida ({tag}) no arquivo de staging '{caminhoStaging}'.");
                        }
                    }
                }

                // Contabiliza apenas vértices cujo bloco natal é este bloco para evitar dupla contagem em fronteiras.
                foreach (VerticeChunkBinario v in verticesChunk.Values)
                {
                    if (ResolverBloco(
                        v.Latitude,
                        v.Longitude,
                        minLat,
                        minLong,
                        alturaCelulaLat,
                        larguraCelulaLong,
                        blocosLinhas,
                        blocosColunas) == bloco)
                    {
                        totalVerticesGlobais++;
                    }
                }

                totalArestasGlobais += arestasUnicas.Count;

                string caminhoChunkFinal = Path.Combine(
                    diretorioCache,
                    $"chunk_{bloco.Linha}_{bloco.Coluna}.bin");

                ChunkBinarioCodec.EscreverArquivo(
                    caminhoChunkFinal,
                    bloco.Linha,
                    bloco.Coluna,
                    verticesChunk.Values,
                    arestasUnicas);

                File.Delete(caminhoStaging);
            }

            return (totalVerticesGlobais, totalArestasGlobais);
        }

        private static void EscreverArestaNoBlocoOrigem(
            StagingWriterPool pool,
            (int Linha, int Coluna) blocoOrigem,
            VerticeChunkBinario origem,
            VerticeChunkBinario destino,
            double distancia,
            double tempo,
            double velocidadeMaxima,
            int quantidadeFaixas,
            string tipoVia)
        {
            BinaryWriter writer = pool.ObterWriter(blocoOrigem);

            // Inclui origem e destino no bloco de origem para suportar arestas que cruzam fronteiras.
            EscreverVerticeStaging(writer, origem);
            EscreverVerticeStaging(writer, destino);

            writer.Write(TagRegistroAresta);
            writer.Write(origem.Id);
            writer.Write(destino.Id);
            writer.Write(distancia);
            writer.Write(tempo);
            writer.Write(velocidadeMaxima);
            writer.Write(quantidadeFaixas);
            writer.Write(tipoVia ?? string.Empty);
        }

        private static void EscreverVerticeStaging(BinaryWriter writer, VerticeChunkBinario vertice)
        {
            writer.Write(TagRegistroVertice);
            writer.Write(vertice.Id);
            writer.Write(vertice.Latitude);
            writer.Write(vertice.Longitude);
        }

        private static bool PossuiAoMenosDoisVerticesDistintos(double[][] coordenadas)
        {
            long? primeiroId = null;

            foreach (double[] ponto in coordenadas)
            {
                long id = IdentificadorVerticeCoordenada.GerarId(latitude: ponto[1], longitude: ponto[0]);
                if (!primeiroId.HasValue)
                {
                    primeiroId = id;
                }
                else if (id != primeiroId.Value)
                {
                    return true;
                }
            }

            return false;
        }

        private static (int Linha, int Coluna) ResolverBloco(
            double latitude,
            double longitude,
            double minLat,
            double minLong,
            double alturaCelulaLat,
            double larguraCelulaLong,
            int blocosLinhas,
            int blocosColunas)
        {
            int linha = Math.Clamp((int)Math.Floor((latitude - minLat) / alturaCelulaLat), 0, blocosLinhas - 1);
            int coluna = Math.Clamp((int)Math.Floor((longitude - minLong) / larguraCelulaLong), 0, blocosColunas - 1);
            return (linha, coluna);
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
                    && metaSalva.BlocosColunas == metaEsperada.BlocosColunas
                    && string.Equals(metaSalva.Formato, metaEsperada.Formato, StringComparison.OrdinalIgnoreCase)
                    && metaSalva.VersaoFormato == metaEsperada.VersaoFormato;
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

            foreach (string arquivoChunk in Directory.EnumerateFiles(diretorioCache, "chunk_*.bin"))
            {
                File.Delete(arquivoChunk);
            }

            RemoverDiretorioStagingSeExistir(Path.Combine(diretorioCache, NomeDiretorioStaging));
        }

        private static void RemoverDiretorioStagingSeExistir(string diretorioStaging)
        {
            if (Directory.Exists(diretorioStaging))
            {
                Directory.Delete(diretorioStaging, recursive: true);
            }
        }

        private static void EscreverTextoAtomico(string caminhoDestino, string conteudo)
        {
            string caminhoTemporario = $"{caminhoDestino}.tmp";
            File.WriteAllText(caminhoTemporario, conteudo, Encoding.UTF8);
            File.Move(caminhoTemporario, caminhoDestino, overwrite: true);
        }

        private static string ObterCaminhoStaging(string diretorioStaging, (int Linha, int Coluna) bloco)
        {
            return Path.Combine(diretorioStaging, $"chunk_{bloco.Linha}_{bloco.Coluna}.stg");
        }

        private readonly record struct ResultadoPassagem1(
            double MinLat,
            double MaxLat,
            double MinLong,
            double MaxLong,
            bool EncontrouVertice,
            int ErrosIgnorados);

        private sealed class StagingWriterPool : IDisposable
        {
            private readonly string _diretorioStaging;
            private readonly int _limiteHandles;
            private readonly Dictionary<(int Linha, int Coluna), LinkedListNode<StagingHandle>> _abertos;
            private readonly LinkedList<StagingHandle> _lru;
            private readonly HashSet<(int Linha, int Coluna)> _blocosComDados;

            public IReadOnlyCollection<(int Linha, int Coluna)> BlocosComDados => _blocosComDados;

            public StagingWriterPool(string diretorioStaging, int limiteHandles)
            {
                _diretorioStaging = diretorioStaging;
                _limiteHandles = limiteHandles;
                _abertos = new Dictionary<(int Linha, int Coluna), LinkedListNode<StagingHandle>>(limiteHandles);
                _lru = new LinkedList<StagingHandle>();
                _blocosComDados = new HashSet<(int Linha, int Coluna)>();
            }

            public BinaryWriter ObterWriter((int Linha, int Coluna) bloco)
            {
                _blocosComDados.Add(bloco);

                if (_abertos.TryGetValue(bloco, out LinkedListNode<StagingHandle>? existente))
                {
                    if (!ReferenceEquals(existente, _lru.First))
                    {
                        _lru.Remove(existente);
                        _lru.AddFirst(existente);
                    }

                    return existente.Value.Writer;
                }

                if (_abertos.Count >= _limiteHandles && _lru.Last is not null)
                {
                    LinkedListNode<StagingHandle> vitima = _lru.Last;
                    _lru.RemoveLast();
                    _abertos.Remove(vitima.Value.Bloco);
                    vitima.Value.Dispose();
                }

                string caminho = ObterCaminhoStaging(_diretorioStaging, bloco);
                var stream = new FileStream(
                    caminho,
                    FileMode.Append,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 16 * 1024,
                    FileOptions.SequentialScan);
                var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: false);

                var handle = new StagingHandle(bloco, writer);
                var novoNo = new LinkedListNode<StagingHandle>(handle);
                _lru.AddFirst(novoNo);
                _abertos.Add(bloco, novoNo);

                return writer;
            }

            public void Dispose()
            {
                foreach (StagingHandle handle in _lru)
                {
                    handle.Dispose();
                }

                _lru.Clear();
                _abertos.Clear();
            }

            private sealed class StagingHandle : IDisposable
            {
                public (int Linha, int Coluna) Bloco { get; }
                public BinaryWriter Writer { get; }

                public StagingHandle((int Linha, int Coluna) bloco, BinaryWriter writer)
                {
                    Bloco = bloco;
                    Writer = writer;
                }

                public void Dispose()
                {
                    Writer.Dispose();
                }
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

            [JsonPropertyName("formato")]
            public string? Formato { get; init; }

            [JsonPropertyName("versaoFormato")]
            public int? VersaoFormato { get; init; }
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
