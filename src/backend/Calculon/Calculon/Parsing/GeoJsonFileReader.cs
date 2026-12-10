using System.Text.Json;

namespace Calculon.Parsing
{
    /// <summary>
    /// Responsável pela leitura em disco (ou stream) e desserialização estruturada
    /// de arquivos GeoJSON (RFC 7946) via <see cref="System.Text.Json"/>.
    /// </summary>
    public class GeoJsonFileReader
    {
        private static readonly JsonSerializerOptions OpcoesJson = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        /// <summary>
        /// Lê e desserializa um arquivo <c>.geojson</c> a partir do caminho informado.
        /// </summary>
        /// <param name="caminhoArquivo">Caminho do arquivo GeoJSON em disco.</param>
        /// <returns>Coleção de feições desserializada e validada na raiz.</returns>
        /// <exception cref="ArquivoGeoJsonNaoEncontradoException">Quando o caminho é vazio ou o arquivo não existe.</exception>
        /// <exception cref="FormatoGeoJsonInvalidoException">Quando o JSON é inválido ou não representa uma <c>FeatureCollection</c>.</exception>
        public GeoJsonFeatureCollection LerArquivo(string caminhoArquivo)
        {
            if (string.IsNullOrWhiteSpace(caminhoArquivo) || !File.Exists(caminhoArquivo))
            {
                throw new ArquivoGeoJsonNaoEncontradoException(caminhoArquivo ?? string.Empty);
            }

            try
            {
                using FileStream stream = File.OpenRead(caminhoArquivo);
                return LerStream(stream);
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
        }

        /// <summary>
        /// Lê e desserializa um documento GeoJSON a partir de um <see cref="Stream"/>.
        /// </summary>
        /// <param name="stream">Fluxo de leitura contendo o conteúdo JSON em UTF-8.</param>
        /// <returns>Coleção de feições desserializada e validada na raiz.</returns>
        /// <exception cref="ArgumentNullException">Quando <paramref name="stream"/> é nulo.</exception>
        /// <exception cref="FormatoGeoJsonInvalidoException">Quando o JSON é malformado ou não possui estrutura raiz <c>FeatureCollection</c>.</exception>
        public GeoJsonFeatureCollection LerStream(Stream stream)
        {
            ArgumentNullException.ThrowIfNull(stream);

            GeoJsonFeatureCollection? colecao;
            try
            {
                colecao = JsonSerializer.Deserialize<GeoJsonFeatureCollection>(stream, OpcoesJson);
            }
            catch (JsonException ex)
            {
                throw new FormatoGeoJsonInvalidoException(
                    $"Conteúdo JSON malformado ao ler o GeoJSON: {ex.Message}",
                    ex);
            }

            if (colecao is null)
            {
                throw new FormatoGeoJsonInvalidoException(
                    "O arquivo GeoJSON está vazio ou não pôde ser desserializado.");
            }

            if (!string.Equals(colecao.Type, "FeatureCollection", StringComparison.OrdinalIgnoreCase))
            {
                throw new FormatoGeoJsonInvalidoException(
                    $"Tipo raiz GeoJSON inválido: '{colecao.Type ?? "<nulo>"}'. Esperado 'FeatureCollection'.");
            }

            if (colecao.Features is null)
            {
                throw new FormatoGeoJsonInvalidoException(
                    "O objeto 'FeatureCollection' não possui a propriedade obrigatória 'features'.");
            }

            return colecao;
        }
    }
}

