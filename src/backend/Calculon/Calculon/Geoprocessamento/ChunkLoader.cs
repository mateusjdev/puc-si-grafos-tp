using System.Text.Json;
using Calculon.Core;

namespace Calculon.Geoprocessamento
{
    /// <summary>
    /// Carrega sob demanda blocos espaciais (chunks) pré-processados em disco
    /// para dentro do <see cref="Grafo"/> em memória, garantindo idempotência
    /// entre carregamentos repetidos e fronteiras compartilhadas.
    /// </summary>
    public class ChunkLoader
    {
        private const string NomeArquivoMapaInfo = "mapa_info.json";
        private const double ToleranciaComparacao = 1e-9;

        private static readonly JsonSerializerOptions OpcoesJson = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly Grafo _grafo;
        private readonly string _diretorioCache;
        private readonly MapaInfoJsonDto _mapaInfo;
        private readonly BoundingBox _boundingBox;
        private readonly double _alturaCelulaLat;
        private readonly double _larguraCelulaLong;
        private readonly HashSet<(int Linha, int Coluna)> _blocosCarregados;

        /// <summary>
        /// Conjunto somente leitura dos índices de blocos já carregados ou verificados
        /// para o grafo ativo.
        /// </summary>
        public IReadOnlyCollection<(int Linha, int Coluna)> BlocosCarregados => _blocosCarregados;

        /// <summary>
        /// Inicializa o carregador de chunks lendo os metadados globais em <c>mapa_info.json</c>.
        /// </summary>
        /// <param name="grafo">Instância do grafo ativo em memória.</param>
        /// <param name="diretorioCache">Caminho do diretório contendo <c>mapa_info.json</c> e os chunks.</param>
        public ChunkLoader(Grafo grafo, string diretorioCache)
        {
            ArgumentNullException.ThrowIfNull(grafo);
            ArgumentException.ThrowIfNullOrWhiteSpace(diretorioCache);

            _grafo = grafo;
            _diretorioCache = diretorioCache;
            _blocosCarregados = new HashSet<(int Linha, int Coluna)>();

            _mapaInfo = LerMapaInfo(_diretorioCache);
            _boundingBox = ValidarEConverterBoundingBox(_mapaInfo);

            _alturaCelulaLat = _mapaInfo.AlturaCelulaLat > 0.0
                ? _mapaInfo.AlturaCelulaLat
                : (_boundingBox.MaxLat - _boundingBox.MinLat) / _mapaInfo.Linhas;

            _larguraCelulaLong = _mapaInfo.LarguraCelulaLong > 0.0
                ? _mapaInfo.LarguraCelulaLong
                : (_boundingBox.MaxLong - _boundingBox.MinLong) / _mapaInfo.Colunas;
        }

        /// <summary>
        /// Carrega o bloco especificado do disco para dentro de <paramref name="grafo"/> de forma idempotente.
        /// </summary>
        /// <param name="bloco">Par <c>(linha, coluna)</c> da célula na matriz espacial.</param>
        /// <param name="grafo">Grafo de destino que receberá os vértices e arestas do bloco.</param>
        public void Carregar((int Linha, int Coluna) bloco, Grafo grafo)
        {
            ArgumentNullException.ThrowIfNull(grafo);
            ValidarIndiceBloco(bloco);

            bool usaGrafoAtivo = ReferenceEquals(grafo, _grafo);
            if (usaGrafoAtivo && _blocosCarregados.Contains(bloco))
            {
                return;
            }

            string caminhoChunk = Path.Combine(
                _diretorioCache,
                $"chunk_{bloco.Linha}_{bloco.Coluna}.json");

            if (!File.Exists(caminhoChunk))
            {
                if (usaGrafoAtivo)
                {
                    _blocosCarregados.Add(bloco);
                }

                return;
            }

            ChunkJsonDto chunk = LerChunk(caminhoChunk);
            InserirChunkNoGrafo(chunk, grafo);

            if (usaGrafoAtivo)
            {
                _blocosCarregados.Add(bloco);
            }
        }

        /// <summary>
        /// Garante que o bloco correspondente à coordenada informada esteja carregado no grafo ativo.
        /// </summary>
        public void EnsureLoaded(Coordenadas coordenada)
        {
            ArgumentNullException.ThrowIfNull(coordenada);

            (int linha, int coluna) bloco = ResolverIndiceBloco(coordenada);
            Carregar(bloco, _grafo);
        }

        /// <summary>
        /// Garante o carregamento de toda a submatriz delimitadora das coordenadas informadas,
        /// acrescida de uma margem de segurança em blocos.
        /// </summary>
        /// <param name="pontos">Conjunto de coordenadas de origem, paradas e destino.</param>
        /// <param name="margemBlocos">Quantidade de blocos extras em torno da submatriz delimitadora.</param>
        public void EnsureRegionLoaded(IEnumerable<Coordenadas> pontos, int margemBlocos = 1)
        {
            ArgumentNullException.ThrowIfNull(pontos);
            if (margemBlocos < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(margemBlocos),
                    margemBlocos,
                    "A margem de blocos não pode ser negativa.");
            }

            var listaPontos = pontos as IList<Coordenadas> ?? pontos.ToList();
            if (listaPontos.Count == 0)
            {
                throw new ArgumentException(
                    "Informe ao menos uma coordenada para carregar a região.",
                    nameof(pontos));
            }

            int minLinha = int.MaxValue;
            int maxLinha = int.MinValue;
            int minColuna = int.MaxValue;
            int maxColuna = int.MinValue;

            // Resolve todos os pontos antes de carregar qualquer chunk para evitar carga parcial em erro de limite.
            foreach (Coordenadas ponto in listaPontos)
            {
                (int linha, int coluna) = ResolverIndiceBloco(ponto);
                minLinha = Math.Min(minLinha, linha);
                maxLinha = Math.Max(maxLinha, linha);
                minColuna = Math.Min(minColuna, coluna);
                maxColuna = Math.Max(maxColuna, coluna);
            }

            int linhaInicio = Math.Max(0, minLinha - margemBlocos);
            int linhaFim = Math.Min(_mapaInfo.Linhas - 1, maxLinha + margemBlocos);
            int colunaInicio = Math.Max(0, minColuna - margemBlocos);
            int colunaFim = Math.Min(_mapaInfo.Colunas - 1, maxColuna + margemBlocos);

            for (int linha = linhaInicio; linha <= linhaFim; linha++)
            {
                for (int coluna = colunaInicio; coluna <= colunaFim; coluna++)
                {
                    Carregar((linha, coluna), _grafo);
                }
            }
        }

        /// <summary>
        /// Retorna os metadados globais do mapa carregados a partir de <c>mapa_info.json</c>.
        /// </summary>
        public InformacoesMapa ObterMetadados()
        {
            return new InformacoesMapa(
                _mapaInfo.TotalVertices,
                _mapaInfo.TotalArestas,
                _boundingBox);
        }

        private (int Linha, int Coluna) ResolverIndiceBloco(Coordenadas coordenada)
        {
            ArgumentNullException.ThrowIfNull(coordenada);

            if (coordenada.Latitude < _boundingBox.MinLat ||
                coordenada.Latitude > _boundingBox.MaxLat ||
                coordenada.Longitude < _boundingBox.MinLong ||
                coordenada.Longitude > _boundingBox.MaxLong)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(coordenada),
                    coordenada,
                    "Coordenada fora dos limites da boundingBox do mapa.");
            }

            int linhaBruta = (int)Math.Floor((coordenada.Latitude - _boundingBox.MinLat) / _alturaCelulaLat);
            int colunaBruta = (int)Math.Floor((coordenada.Longitude - _boundingBox.MinLong) / _larguraCelulaLong);

            int linha = Math.Clamp(linhaBruta, 0, _mapaInfo.Linhas - 1);
            int coluna = Math.Clamp(colunaBruta, 0, _mapaInfo.Colunas - 1);

            return (linha, coluna);
        }

        private void ValidarIndiceBloco((int Linha, int Coluna) bloco)
        {
            if (bloco.Linha < 0 || bloco.Linha >= _mapaInfo.Linhas)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(bloco),
                    bloco.Linha,
                    $"Índice de linha fora do intervalo [0, {_mapaInfo.Linhas - 1}].");
            }

            if (bloco.Coluna < 0 || bloco.Coluna >= _mapaInfo.Colunas)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(bloco),
                    bloco.Coluna,
                    $"Índice de coluna fora do intervalo [0, {_mapaInfo.Colunas - 1}].");
            }
        }

        private static MapaInfoJsonDto LerMapaInfo(string diretorioCache)
        {
            string caminhoMapaInfo = Path.Combine(diretorioCache, NomeArquivoMapaInfo);
            if (!File.Exists(caminhoMapaInfo))
            {
                throw new FileNotFoundException(
                    $"Arquivo de metadados não encontrado: {caminhoMapaInfo}",
                    caminhoMapaInfo);
            }

            string json = File.ReadAllText(caminhoMapaInfo);
            MapaInfoJsonDto? mapaInfo = JsonSerializer.Deserialize<MapaInfoJsonDto>(json, OpcoesJson);

            return mapaInfo ?? throw new InvalidDataException(
                $"Conteúdo inválido em {caminhoMapaInfo}.");
        }

        private static BoundingBox ValidarEConverterBoundingBox(MapaInfoJsonDto mapaInfo)
        {
            if (mapaInfo.Linhas <= 0 || mapaInfo.Colunas <= 0)
            {
                throw new InvalidDataException(
                    "Os campos 'linhas' e 'colunas' de mapa_info.json devem ser maiores que zero.");
            }

            if (mapaInfo.BoundingBox is null)
            {
                throw new InvalidDataException(
                    "O campo 'boundingBox' é obrigatório em mapa_info.json.");
            }

            BoundingBoxJsonDto bbox = mapaInfo.BoundingBox;
            if (bbox.MaxLat <= bbox.MinLat || bbox.MaxLong <= bbox.MinLong)
            {
                throw new InvalidDataException(
                    "A 'boundingBox' de mapa_info.json possui limites inválidos.");
            }

            return new BoundingBox(bbox.MinLat, bbox.MaxLat, bbox.MinLong, bbox.MaxLong);
        }

        private static ChunkJsonDto LerChunk(string caminhoChunk)
        {
            string json = File.ReadAllText(caminhoChunk);
            ChunkJsonDto? chunk = JsonSerializer.Deserialize<ChunkJsonDto>(json, OpcoesJson);

            return chunk ?? throw new InvalidDataException(
                $"Conteúdo inválido no arquivo de chunk: {caminhoChunk}");
        }

        private static void InserirChunkNoGrafo(ChunkJsonDto chunk, Grafo grafo)
        {
            foreach (VerticeJsonDto v in chunk.Vertices)
            {
                if (grafo.ObterVertice(v.Id) is null)
                {
                    grafo.AdicionarVertice(new Vertice(v.Id, v.Latitude, v.Longitude));
                }
            }

            foreach (ArestaJsonDto arestaDto in chunk.Arestas)
            {
                Vertice? origem = grafo.ObterVertice(arestaDto.OrigemId);
                Vertice? destino = grafo.ObterVertice(arestaDto.DestinoId);

                if (origem is null || destino is null)
                {
                    continue;
                }

                // Alternativa A: converte para m/s para que Aresta.Tempo = Distancia / VelocidadeMaxima
                // preserve exatamente o tempo em segundos sem alterar o construtor de Aresta.
                double velocidadeEfetivaMs = ObterVelocidadeEfetivaMs(arestaDto);

                if (ArestaJaExiste(grafo, arestaDto, velocidadeEfetivaMs))
                {
                    continue;
                }

                var novaAresta = new Aresta(
                    origem,
                    destino,
                    arestaDto.Distancia,
                    velocidadeEfetivaMs,
                    arestaDto.TipoVia,
                    arestaDto.QuantidadeFaixas);

                grafo.AdicionarAresta(novaAresta);
            }
        }

        private static double ObterVelocidadeEfetivaMs(ArestaJsonDto dto)
        {
            if (dto.Tempo > 0.0 && dto.Distancia > 0.0)
            {
                return dto.Distancia / dto.Tempo;
            }

            if (dto.VelocidadeMaxima > 0.0)
            {
                return dto.VelocidadeMaxima / 3.6;
            }

            throw new InvalidDataException(
                $"Aresta {dto.OrigemId}->{dto.DestinoId} possui velocidade e tempo inválidos.");
        }

        private static bool ArestaJaExiste(Grafo grafo, ArestaJsonDto dto, double velocidadeEfetivaMs)
        {
            List<Aresta> vizinhos = grafo.ObterVizinhos(dto.OrigemId);

            foreach (Aresta existente in vizinhos)
            {
                if (existente.Destino.Id == dto.DestinoId &&
                    Math.Abs(existente.Distancia - dto.Distancia) < ToleranciaComparacao &&
                    Math.Abs(existente.VelocidadeMaxima - velocidadeEfetivaMs) < ToleranciaComparacao &&
                    string.Equals(existente.TipoVia, dto.TipoVia, StringComparison.Ordinal) &&
                    existente.QuantidadeFaixas == dto.QuantidadeFaixas)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
