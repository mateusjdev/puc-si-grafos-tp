using System.Buffers;
using System.Text.Json;

namespace Calculon.Parsing
{
    /// <summary>
    /// Leitor streaming forward-only para arquivos GeoJSON (<c>FeatureCollection</c>) baseado em
    /// <see cref="Utf8JsonReader"/> e buffers alugados via <see cref="ArrayPool{T}"/>.
    /// Enumera uma <see cref="GeoJsonFeature"/> por vez em memória limitada, sem materializar
    /// a coleção completa em RAM.
    /// </summary>
    public class GeoJsonStreamingReader
    {
        public const int TamanhoBufferPadrao = 256 * 1024; // 256 KB
        private const int TamanhoBufferMinimo = 32;

        private static readonly JsonReaderOptions OpcoesLeitor = new()
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        private static readonly JsonSerializerOptions OpcoesJson = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        private readonly int _tamanhoBufferInicial;

        public GeoJsonStreamingReader(int tamanhoBufferInicial = TamanhoBufferPadrao)
        {
            if (tamanhoBufferInicial < TamanhoBufferMinimo)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(tamanhoBufferInicial),
                    tamanhoBufferInicial,
                    $"O tamanho inicial do buffer deve ser de pelo menos {TamanhoBufferMinimo} bytes.");
            }

            _tamanhoBufferInicial = tamanhoBufferInicial;
        }

        /// <summary>
        /// Enumera as features de um arquivo <c>.geojson</c> em disco sem carregá-lo inteiro em memória.
        /// </summary>
        public IEnumerable<GeoJsonFeature?> LerArquivo(string caminhoArquivo)
        {
            if (string.IsNullOrWhiteSpace(caminhoArquivo) || !File.Exists(caminhoArquivo))
            {
                throw new ArquivoGeoJsonNaoEncontradoException(caminhoArquivo ?? string.Empty);
            }

            return LerArquivoInterno(caminhoArquivo);
        }

        /// <summary>
        /// Enumera as features de um fluxo UTF-8 contendo um objeto GeoJSON <c>FeatureCollection</c>.
        /// </summary>
        public IEnumerable<GeoJsonFeature?> LerStream(Stream stream)
        {
            ArgumentNullException.ThrowIfNull(stream);
            return LerStreamInterno(stream);
        }

        private IEnumerable<GeoJsonFeature?> LerArquivoInterno(string caminhoArquivo)
        {
            FileStream stream;
            try
            {
                stream = new FileStream(
                    caminhoArquivo,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    bufferSize: 64 * 1024,
                    FileOptions.SequentialScan);
            }
            catch (FileNotFoundException ex)
            {
                throw new ArquivoGeoJsonNaoEncontradoException(
                    caminhoArquivo,
                    $"Arquivo GeoJSON não encontrado: '{caminhoArquivo}'.",
                    ex);
            }
            catch (DirectoryNotFoundException ex)
            {
                throw new ArquivoGeoJsonNaoEncontradoException(
                    caminhoArquivo,
                    $"Diretório do arquivo GeoJSON não encontrado: '{caminhoArquivo}'.",
                    ex);
            }

            using (stream)
            {
                foreach (GeoJsonFeature? feature in LerStreamInterno(stream))
                {
                    yield return feature;
                }
            }
        }

        private IEnumerable<GeoJsonFeature?> LerStreamInterno(Stream stream)
        {
            using var cursor = new StreamingBufferCursor(stream, _tamanhoBufferInicial);

            if (!cursor.LerProximoToken(out JsonTokenType primeiroToken))
            {
                throw new FormatoGeoJsonInvalidoException(
                    "O arquivo GeoJSON está vazio ou não pôde ser desserializado.");
            }

            if (primeiroToken != JsonTokenType.StartObject)
            {
                throw new FormatoGeoJsonInvalidoException(
                    $"Raiz GeoJSON inválida: esperado objeto JSON ('StartObject'), obtido '{primeiroToken}'.");
            }

            string? tipoRaiz = null;
            bool encontrouFeatures = false;

            while (true)
            {
                if (!cursor.LerProximoToken(out JsonTokenType token))
                {
                    throw new FormatoGeoJsonInvalidoException(
                        "Conteúdo JSON truncado ao ler o objeto raiz 'FeatureCollection'.");
                }

                if (token == JsonTokenType.EndObject)
                {
                    break;
                }

                if (token != JsonTokenType.PropertyName)
                {
                    throw new FormatoGeoJsonInvalidoException(
                        $"Token inesperado no objeto raiz GeoJSON: '{token}'.");
                }

                string nomePropriedade = cursor.UltimoTexto ?? string.Empty;

                if (string.Equals(nomePropriedade, "type", StringComparison.OrdinalIgnoreCase))
                {
                    if (!cursor.LerProximoToken(out JsonTokenType valorTipoToken))
                    {
                        throw new FormatoGeoJsonInvalidoException(
                            "Conteúdo JSON truncado ao ler a propriedade 'type'.");
                    }

                    tipoRaiz = valorTipoToken == JsonTokenType.String
                        ? cursor.UltimoTexto
                        : null;

                    if (!string.Equals(tipoRaiz, "FeatureCollection", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new FormatoGeoJsonInvalidoException(
                            $"Tipo raiz GeoJSON inválido: '{tipoRaiz ?? "<nulo>"}'. Esperado 'FeatureCollection'.");
                    }
                }
                else if (string.Equals(nomePropriedade, "features", StringComparison.OrdinalIgnoreCase))
                {
                    encontrouFeatures = true;

                    if (!cursor.LerProximoToken(out JsonTokenType inicioArray))
                    {
                        throw new FormatoGeoJsonInvalidoException(
                            "Conteúdo JSON truncado ao ler a propriedade 'features'.");
                    }

                    if (inicioArray != JsonTokenType.StartArray)
                    {
                        throw new FormatoGeoJsonInvalidoException(
                            "A propriedade 'features' de 'FeatureCollection' deve ser um array JSON.");
                    }

                    while (cursor.TentarLerProximaFeature(out GeoJsonFeature? feature))
                    {
                        yield return feature;
                    }
                }
                else
                {
                    cursor.PularValor();
                }
            }

            if (!string.Equals(tipoRaiz, "FeatureCollection", StringComparison.OrdinalIgnoreCase))
            {
                throw new FormatoGeoJsonInvalidoException(
                    $"Tipo raiz GeoJSON inválido: '{tipoRaiz ?? "<nulo>"}'. Esperado 'FeatureCollection'.");
            }

            if (!encontrouFeatures)
            {
                throw new FormatoGeoJsonInvalidoException(
                    "O objeto 'FeatureCollection' não possui a propriedade obrigatória 'features'.");
            }
        }

        private sealed class StreamingBufferCursor : IDisposable
        {
            private readonly Stream _stream;
            private byte[] _buffer;
            private int _bytesBuffered;
            private int _bytesConsumed;
            private bool _isFinalBlock;
            private bool _bomVerificado;
            private JsonReaderState _readerState;

            public string? UltimoTexto { get; private set; }

            public StreamingBufferCursor(Stream stream, int tamanhoInicial)
            {
                _stream = stream;
                _buffer = ArrayPool<byte>.Shared.Rent(tamanhoInicial);
                _readerState = new JsonReaderState(OpcoesLeitor);
            }

            public bool LerProximoToken(out JsonTokenType tokenType)
            {
                while (true)
                {
                    int disponivel = _bytesBuffered - _bytesConsumed;
                    if (disponivel == 0 && !_isFinalBlock)
                    {
                        PreencherBuffer();
                        disponivel = _bytesBuffered - _bytesConsumed;
                    }

                    try
                    {
                        var reader = new Utf8JsonReader(
                            _buffer.AsSpan(_bytesConsumed, disponivel),
                            _isFinalBlock,
                            _readerState);

                        if (reader.Read())
                        {
                            tokenType = reader.TokenType;
                            UltimoTexto = tokenType is JsonTokenType.PropertyName or JsonTokenType.String
                                ? reader.GetString()
                                : null;
                            _bytesConsumed += (int)reader.BytesConsumed;
                            _readerState = reader.CurrentState;
                            return true;
                        }

                        if (_isFinalBlock)
                        {
                            tokenType = JsonTokenType.None;
                            UltimoTexto = null;
                            return false;
                        }
                    }
                    catch (JsonException ex)
                    {
                        throw new FormatoGeoJsonInvalidoException(
                            $"Conteúdo JSON malformado ao ler o GeoJSON: {ex.Message}",
                            ex);
                    }

                    CompactarEPreencher();
                }
            }

            public bool TentarLerProximaFeature(out GeoJsonFeature? feature)
            {
                while (true)
                {
                    int disponivel = _bytesBuffered - _bytesConsumed;
                    if (disponivel == 0 && !_isFinalBlock)
                    {
                        PreencherBuffer();
                        disponivel = _bytesBuffered - _bytesConsumed;
                    }

                    int startOffset = _bytesConsumed;
                    JsonReaderState startState = _readerState;

                    try
                    {
                        var reader = new Utf8JsonReader(
                            _buffer.AsSpan(startOffset, disponivel),
                            _isFinalBlock,
                            startState);

                        if (!reader.Read())
                        {
                            if (_isFinalBlock)
                            {
                                throw new FormatoGeoJsonInvalidoException(
                                    "Conteúdo JSON truncado dentro do array 'features'.");
                            }

                            CompactarEPreencher();
                            continue;
                        }

                        if (reader.TokenType == JsonTokenType.EndArray)
                        {
                            _bytesConsumed = startOffset + (int)reader.BytesConsumed;
                            _readerState = reader.CurrentState;
                            feature = null;
                            return false;
                        }

                        if (reader.TokenType == JsonTokenType.Null)
                        {
                            _bytesConsumed = startOffset + (int)reader.BytesConsumed;
                            _readerState = reader.CurrentState;
                            feature = null;
                            return true;
                        }

                        if (reader.TokenType != JsonTokenType.StartObject)
                        {
                            throw new FormatoGeoJsonInvalidoException(
                                $"Elemento inválido no array 'features': esperado objeto ou null, obtido '{reader.TokenType}'.");
                        }

                        int tokenStartInSlice = (int)reader.TokenStartIndex;

                        if (!reader.TrySkip())
                        {
                            if (_isFinalBlock)
                            {
                                throw new FormatoGeoJsonInvalidoException(
                                    "Conteúdo JSON truncado dentro de uma feature em 'features'.");
                            }

                            CompactarEPreencher();
                            continue;
                        }

                        int endInSlice = (int)reader.BytesConsumed;
                        ReadOnlySpan<byte> featureSlice = _buffer.AsSpan(
                            startOffset + tokenStartInSlice,
                            endInSlice - tokenStartInSlice);

                        feature = JsonSerializer.Deserialize<GeoJsonFeature>(featureSlice, OpcoesJson);
                        _bytesConsumed = startOffset + endInSlice;
                        _readerState = reader.CurrentState;
                        return true;
                    }
                    catch (JsonException ex)
                    {
                        throw new FormatoGeoJsonInvalidoException(
                            $"Conteúdo JSON malformado ao ler feature do GeoJSON: {ex.Message}",
                            ex);
                    }
                }
            }

            public void PularValor()
            {
                if (!LerProximoToken(out JsonTokenType token))
                {
                    throw new FormatoGeoJsonInvalidoException(
                        "Conteúdo JSON truncado ao ignorar propriedade do objeto raiz.");
                }

                if (token is not (JsonTokenType.StartObject or JsonTokenType.StartArray))
                {
                    return;
                }

                int profundidade = 1;
                while (profundidade > 0)
                {
                    if (!LerProximoToken(out JsonTokenType proximo))
                    {
                        throw new FormatoGeoJsonInvalidoException(
                            "Conteúdo JSON truncado ao ignorar bloco do objeto raiz.");
                    }

                    if (proximo is JsonTokenType.StartObject or JsonTokenType.StartArray)
                    {
                        profundidade++;
                    }
                    else if (proximo is JsonTokenType.EndObject or JsonTokenType.EndArray)
                    {
                        profundidade--;
                    }
                }
            }

            private void PreencherBuffer()
            {
                _bytesConsumed = 0;
                _bytesBuffered = 0;

                int lidos = LerDoStream(_buffer, 0, _buffer.Length);
                _bytesBuffered = lidos;
                if (lidos == 0)
                {
                    _isFinalBlock = true;
                }

                VerificarERemoverBom();
            }

            private void CompactarEPreencher()
            {
                int restante = _bytesBuffered - _bytesConsumed;

                if (restante > 0 && _bytesConsumed > 0)
                {
                    Buffer.BlockCopy(_buffer, _bytesConsumed, _buffer, 0, restante);
                }

                _bytesConsumed = 0;
                _bytesBuffered = restante;

                if (_bytesBuffered == _buffer.Length)
                {
                    byte[] novoBuffer = ArrayPool<byte>.Shared.Rent(_buffer.Length * 2);
                    Buffer.BlockCopy(_buffer, 0, novoBuffer, 0, _bytesBuffered);
                    ArrayPool<byte>.Shared.Return(_buffer);
                    _buffer = novoBuffer;
                }

                int lidos = LerDoStream(_buffer, _bytesBuffered, _buffer.Length - _bytesBuffered);
                _bytesBuffered += lidos;
                if (lidos == 0)
                {
                    _isFinalBlock = true;
                }

                VerificarERemoverBom();
            }

            private void VerificarERemoverBom()
            {
                if (_bomVerificado)
                {
                    return;
                }

                if (_bytesBuffered >= 3)
                {
                    _bomVerificado = true;
                    if (_buffer[0] == 0xEF && _buffer[1] == 0xBB && _buffer[2] == 0xBF)
                    {
                        _bytesConsumed = 3;
                    }
                }
                else if (_isFinalBlock)
                {
                    _bomVerificado = true;
                }
            }

            private int LerDoStream(byte[] destino, int offset, int count)
            {
                int totalLido = 0;
                while (totalLido < count)
                {
                    int lido = _stream.Read(destino, offset + totalLido, count - totalLido);
                    if (lido == 0)
                    {
                        break;
                    }

                    totalLido += lido;
                }

                return totalLido;
            }

            public void Dispose()
            {
                byte[]? buffer = Interlocked.Exchange(ref _buffer!, null);
                if (buffer is not null)
                {
                    ArrayPool<byte>.Shared.Return(buffer);
                }
            }
        }
    }
}
