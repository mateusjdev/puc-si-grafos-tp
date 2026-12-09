using System.Text;
using Calculon.Core;

namespace Calculon.Parsing
{
    /// <summary>
    /// Fachada principal de ingestão e parsing de arquivos GeoJSON do OpenStreetMap
    /// para construção do <see cref="Grafo"/> direcionado e ponderado.
    /// </summary>
    public class GeoJsonParser
    {
        private readonly GeoJsonFileReader _leitor;
        private readonly TransformacaoDados _transformador;
        private readonly bool _modoEstrito;

        /// <summary>
        /// Inconsistências de features descartadas na última execução em modo resiliente.
        /// </summary>
        public IReadOnlyList<GeoJsonParseException> ErrosIgnorados => _transformador.ErrosIgnorados;

        /// <summary>
        /// Inicializa uma instância do parser com seus componentes padrão.
        /// </summary>
        /// <param name="modoEstrito">
        /// Quando <c>false</c> (padrão), feições individuais inválidas são ignoradas sem interromper a carga do mapa.
        /// Quando <c>true</c>, qualquer geometria ou atributo viário inválido interrompe o parsing lançando exceção.
        /// </param>
        public GeoJsonParser(bool modoEstrito = false)
            : this(new GeoJsonFileReader(), new TransformacaoDados(), modoEstrito)
        {
        }

        /// <summary>
        /// Inicializa uma instância do parser com dependências explícitas (útil para injeção e testes).
        /// </summary>
        public GeoJsonParser(
            GeoJsonFileReader leitor,
            TransformacaoDados transformador,
            bool modoEstrito = false)
        {
            _leitor = leitor ?? throw new ArgumentNullException(nameof(leitor));
            _transformador = transformador ?? throw new ArgumentNullException(nameof(transformador));
            _modoEstrito = modoEstrito;
        }

        /// <summary>
        /// Lê um arquivo <c>.geojson</c> em disco e retorna o <see cref="Grafo"/> populado.
        /// </summary>
        public Grafo ParseArquivo(string caminhoArquivo)
        {
            GeoJsonFeatureCollection colecao = _leitor.LerArquivo(caminhoArquivo);
            return _transformador.ConstruirGrafo(colecao, _modoEstrito);
        }

        /// <summary>
        /// Lê um documento GeoJSON a partir de um <see cref="Stream"/> e retorna o <see cref="Grafo"/> populado.
        /// </summary>
        public Grafo ParseStream(Stream stream)
        {
            GeoJsonFeatureCollection colecao = _leitor.LerStream(stream);
            return _transformador.ConstruirGrafo(colecao, _modoEstrito);
        }

        /// <summary>
        /// Executa o parsing diretamente a partir de uma string JSON no formato GeoJSON.
        /// </summary>
        public Grafo ParseJson(string conteudoJson)
        {
            if (string.IsNullOrWhiteSpace(conteudoJson))
            {
                throw new FormatoGeoJsonInvalidoException("O conteúdo GeoJSON está vazio.");
            }

            byte[] bytes = Encoding.UTF8.GetBytes(conteudoJson);
            using var stream = new MemoryStream(bytes);
            return ParseStream(stream);
        }
    }
}

