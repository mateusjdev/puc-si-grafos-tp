using System.Globalization;
using Calculon.Core;

namespace Calculon.Parsing
{
    /// <summary>
    /// Converte uma coleção GeoJSON desserializada em um <see cref="Grafo"/> direcionado e ponderado,
    /// realizando deduplicação geométrica de vértices em interseções e populando arestas com pesos de distância e tempo.
    /// </summary>
    public class TransformacaoDados
    {
        private readonly ConversorAtributos _conversorAtributos;
        private readonly ConversorGeometria _conversorGeometria;
        private readonly int _precisaoCasasDecimais;
        private readonly string _formatoCoordenada;

        private Dictionary<string, Vertice> _indiceVertices;
        private long _proximoIdVertice;
        private readonly List<GeoJsonParseException> _errosIgnorados;

        /// <summary>
        /// Lista somente leitura de inconsistências em features individuais descartadas
        /// na última execução em modo resiliente (<c>modoEstrito = false</c>).
        /// </summary>
        public IReadOnlyList<GeoJsonParseException> ErrosIgnorados => _errosIgnorados;

        public TransformacaoDados(
            ConversorAtributos? conversorAtributos = null,
            ConversorGeometria? conversorGeometria = null,
            int precisaoCasasDecimais = 6)
        {
            if (precisaoCasasDecimais < 0 || precisaoCasasDecimais > 15)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(precisaoCasasDecimais),
                    precisaoCasasDecimais,
                    "A precisão em casas decimais deve estar entre 0 e 15.");
            }

            _conversorAtributos = conversorAtributos ?? new ConversorAtributos();
            _conversorGeometria = conversorGeometria ?? new ConversorGeometria();
            _precisaoCasasDecimais = precisaoCasasDecimais;
            _formatoCoordenada = $"F{_precisaoCasasDecimais}";

            _indiceVertices = new Dictionary<string, Vertice>(StringComparer.Ordinal);
            _proximoIdVertice = 1;
            _errosIgnorados = new List<GeoJsonParseException>();
        }

        /// <summary>
        /// Constrói um <see cref="Grafo"/> a partir da coleção GeoJSON informada.
        /// </summary>
        /// <param name="colecao">Coleção de features desserializada do arquivo <c>.geojson</c>.</param>
        /// <param name="modoEstrito">
        /// Quando <c>true</c>, propaga exceções de geometria ou atributo inválido na primeira ocorrência.
        /// Quando <c>false</c>, registra a falha em <see cref="ErrosIgnorados"/> e ignora a feature inconsistente.
        /// </param>
        /// <returns>Grafo direcionado e ponderado populado com vértices deduplicados e arestas válidas.</returns>
        public Grafo ConstruirGrafo(GeoJsonFeatureCollection colecao, bool modoEstrito = false)
        {
            ArgumentNullException.ThrowIfNull(colecao);

            if (colecao.Features is null)
            {
                throw new FormatoGeoJsonInvalidoException(
                    "A coleção GeoJSON não possui lista de 'features'.");
            }

            var grafo = new Grafo();
            _indiceVertices = new Dictionary<string, Vertice>(StringComparer.Ordinal);
            _proximoIdVertice = 1;
            _errosIgnorados.Clear();

            foreach (GeoJsonFeature? feature in colecao.Features)
            {
                if (feature is null)
                {
                    var erroNulo = new FormatoGeoJsonInvalidoException(
                        "Encontrada feature nula na coleção GeoJSON.");
                    if (modoEstrito)
                    {
                        throw erroNulo;
                    }

                    _errosIgnorados.Add(erroNulo);
                    continue;
                }

                // Filtra feições que não pertencem à malha viária veicular (ex.: footway, cycleway, prédios).
                if (!_conversorAtributos.ViaTrafegavel(feature.Properties))
                {
                    continue;
                }

                try
                {
                    ProcessarFeature(feature, grafo, modoEstrito);
                }
                catch (GeoJsonParseException ex)
                {
                    if (modoEstrito)
                    {
                        throw;
                    }

                    _errosIgnorados.Add(ex);
                }
            }

            return grafo;
        }

        private void ProcessarFeature(GeoJsonFeature feature, Grafo grafo, bool modoEstrito)
        {
            _conversorGeometria.ValidarLineString(feature.Geometry, feature.Id);
            AtributosVia atributos = _conversorAtributos.Converter(feature.Properties, feature.Id, modoEstrito);

            double[][] coordenadas = feature.Geometry!.Coordinates!;

            // Evita criar vértices órfãos quando todos os pontos colapsam na mesma coordenada arredondada.
            if (!PossuiAoMenosDoisPontosDistintos(coordenadas))
            {
                return;
            }

            var verticesDaVia = new List<Vertice>(coordenadas.Length);
            foreach (double[] ponto in coordenadas)
            {
                // RFC 7946 define a ordem [longitude, latitude]; inverte explicitamente para (latitude, longitude).
                double longitude = ponto[0];
                double latitude = ponto[1];

                Vertice vertice = ObterOuCriarVertice(latitude, longitude, grafo);
                verticesDaVia.Add(vertice);
            }

            List<Aresta> arestas = _conversorGeometria.ConverterSegmentos(verticesDaVia, atributos);
            foreach (Aresta aresta in arestas)
            {
                grafo.AdicionarAresta(aresta);
            }
        }

        private bool PossuiAoMenosDoisPontosDistintos(double[][] coordenadas)
        {
            string? primeiraChave = null;

            foreach (double[] ponto in coordenadas)
            {
                string chave = GerarChaveCoordenada(latitude: ponto[1], longitude: ponto[0]);
                if (primeiraChave is null)
                {
                    primeiraChave = chave;
                }
                else if (!string.Equals(chave, primeiraChave, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private Vertice ObterOuCriarVertice(double latitude, double longitude, Grafo grafo)
        {
            string chave = GerarChaveCoordenada(latitude, longitude);
            if (_indiceVertices.TryGetValue(chave, out Vertice? existente))
            {
                return existente;
            }

            double latNormalizada = NormalizarCoordenada(latitude);
            double lonNormalizada = NormalizarCoordenada(longitude);

            var novoVertice = new Vertice(_proximoIdVertice++, latNormalizada, lonNormalizada);
            _indiceVertices.Add(chave, novoVertice);
            grafo.AdicionarVertice(novoVertice);

            return novoVertice;
        }

        private string GerarChaveCoordenada(double latitude, double longitude)
        {
            double latArredondada = NormalizarCoordenada(latitude);
            double lonArredondada = NormalizarCoordenada(longitude);

            return string.Concat(
                latArredondada.ToString(_formatoCoordenada, CultureInfo.InvariantCulture),
                ",",
                lonArredondada.ToString(_formatoCoordenada, CultureInfo.InvariantCulture));
        }

        private double NormalizarCoordenada(double valor)
        {
            double arredondado = Math.Round(valor, _precisaoCasasDecimais, MidpointRounding.AwayFromZero);
            return arredondado == 0.0 ? 0.0 : arredondado;
        }
    }
}

