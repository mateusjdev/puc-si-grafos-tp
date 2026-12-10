using Calculon.Core;
using Calculon.Geoprocessamento;

namespace Calculon.Parsing
{
    /// <summary>
    /// Valida geometrias <c>LineString</c> do GeoJSON e converte sequências de vértices
    /// em arestas direcionadas com cálculo de distância geodésica (Haversine) e tempo teórico.
    /// </summary>
    public class ConversorGeometria
    {
        /// <summary>
        /// Valida se a geometria é um <c>LineString</c> bem formado com ao menos dois pontos
        /// dentro dos limites geográficos válidos (<c>longitude ∈ [-180, 180]</c> e <c>latitude ∈ [-90, 90]</c>).
        /// </summary>
        /// <exception cref="GeometriaInvalidaException">Quando a geometria é nula, não é <c>LineString</c> ou possui coordenadas inválidas.</exception>
        public void ValidarLineString(GeoJsonGeometry? geometria, string? featureId = null)
        {
            if (geometria is null)
            {
                throw new GeometriaInvalidaException(
                    "A feature não possui objeto 'geometry'.",
                    tipoGeometria: null,
                    featureId: featureId);
            }

            if (!string.Equals(geometria.Type, "LineString", StringComparison.OrdinalIgnoreCase))
            {
                throw new GeometriaInvalidaException(
                    $"Tipo de geometria '{geometria.Type ?? "<nulo>"}' não suportado; esperado 'LineString'.",
                    tipoGeometria: geometria.Type,
                    featureId: featureId);
            }

            if (geometria.Coordinates is null || geometria.Coordinates.Length < 2)
            {
                throw new GeometriaInvalidaException(
                    "Uma geometria 'LineString' deve possuir ao menos 2 pares de coordenadas válidos.",
                    tipoGeometria: geometria.Type,
                    featureId: featureId);
            }

            for (int i = 0; i < geometria.Coordinates.Length; i++)
            {
                double[]? ponto = geometria.Coordinates[i];
                if (ponto is null || ponto.Length < 2)
                {
                    throw new GeometriaInvalidaException(
                        $"Coordenada no índice {i} não contém o par [longitude, latitude].",
                        tipoGeometria: geometria.Type,
                        featureId: featureId);
                }

                double longitude = ponto[0];
                double latitude = ponto[1];

                if (double.IsNaN(longitude) || double.IsInfinity(longitude) ||
                    longitude < -180.0 || longitude > 180.0)
                {
                    throw new GeometriaInvalidaException(
                        $"Longitude fora do intervalo válido [-180, 180] no índice {i}: {longitude}.",
                        tipoGeometria: geometria.Type,
                        featureId: featureId);
                }

                if (double.IsNaN(latitude) || double.IsInfinity(latitude) ||
                    latitude < -90.0 || latitude > 90.0)
                {
                    throw new GeometriaInvalidaException(
                        $"Latitude fora do intervalo válido [-90, 90] no índice {i}: {latitude}.",
                        tipoGeometria: geometria.Type,
                        featureId: featureId);
                }
            }
        }

        /// <summary>
        /// Converte uma sequência ordenada de vértices de um <c>LineString</c> em arestas direcionadas,
        /// respeitando o sentido da via e calculando distância física (metros) e tempo teórico (segundos).
        /// </summary>
        public List<Aresta> ConverterSegmentos(IReadOnlyList<Vertice> vertices, AtributosVia atributos)
        {
            ArgumentNullException.ThrowIfNull(vertices);
            ArgumentNullException.ThrowIfNull(atributos);

            var arestas = new List<Aresta>();
            if (vertices.Count < 2)
            {
                return arestas;
            }

            // Converte km/h para m/s para que Aresta.Tempo = Distancia / VelocidadeMaxima
            // preserve exatamente o tempo teórico em segundos (t = 3.6 * d / v_kmh) sem alterar Core/Aresta.cs,
            // mantendo compatibilidade com ChunkLoader e os algoritmos de roteamento.
            double velocidadeEfetivaMs = atributos.VelocidadeMaxima / 3.6;
            int quantidadeFaixas = atributos.QuantidadeFaixas ?? -1;

            for (int i = 0; i < vertices.Count - 1; i++)
            {
                Vertice origem = vertices[i];
                Vertice destino = vertices[i + 1];

                // Ignora auto-laços degenerados quando dois pontos consecutivos colapsam no mesmo vértice.
                if (origem.Id == destino.Id)
                {
                    continue;
                }

                double distanciaMetros = CalcularDistanciaHaversine(origem, destino);
                double tempoSegundos = CalcularTempoSegundos(distanciaMetros, atributos.VelocidadeMaxima);
                double velocidadeAresta = distanciaMetros > 0.0 && tempoSegundos > 0.0
                    ? distanciaMetros / tempoSegundos
                    : velocidadeEfetivaMs;

                switch (atributos.Sentido)
                {
                    case SentidoVia.MaoUnicaDireta:
                        arestas.Add(new Aresta(
                            origem,
                            destino,
                            distanciaMetros,
                            velocidadeAresta,
                            atributos.TipoVia,
                            quantidadeFaixas));
                        break;

                    case SentidoVia.MaoUnicaReversa:
                        arestas.Add(new Aresta(
                            destino,
                            origem,
                            distanciaMetros,
                            velocidadeAresta,
                            atributos.TipoVia,
                            quantidadeFaixas));
                        break;

                    case SentidoVia.MaoDupla:
                    default:
                        arestas.Add(new Aresta(
                            origem,
                            destino,
                            distanciaMetros,
                            velocidadeAresta,
                            atributos.TipoVia,
                            quantidadeFaixas));
                        arestas.Add(new Aresta(
                            destino,
                            origem,
                            distanciaMetros,
                            velocidadeAresta,
                            atributos.TipoVia,
                            quantidadeFaixas));
                        break;
                }
            }

            return arestas;
        }

        /// <summary>
        /// Calcula a distância geodésica em metros entre dois vértices utilizando a fórmula de Haversine.
        /// </summary>
        public double CalcularDistanciaHaversine(Vertice origem, Vertice destino)
        {
            ArgumentNullException.ThrowIfNull(origem);
            ArgumentNullException.ThrowIfNull(destino);

            return CalculoGeodesico.CalcularDistanciaHaversineMetros(
                origem.Latitude,
                origem.Longitude,
                destino.Latitude,
                destino.Longitude);
        }

        /// <summary>
        /// Calcula o tempo teórico de deslocamento em segundos pela expressão <c>t(e) = 3,6 * d(e) / v(e)</c>.
        /// </summary>
        /// <param name="distanciaMetros">Distância do trecho em metros (não negativa).</param>
        /// <param name="velocidadeKmh">Velocidade máxima da via em km/h (estritamente positiva).</param>
        public double CalcularTempoSegundos(double distanciaMetros, double velocidadeKmh)
        {
            if (double.IsNaN(distanciaMetros) || double.IsInfinity(distanciaMetros) || distanciaMetros < 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(distanciaMetros),
                    distanciaMetros,
                    "A distância em metros deve ser um número finito não negativo.");
            }

            if (double.IsNaN(velocidadeKmh) || double.IsInfinity(velocidadeKmh) || velocidadeKmh <= 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(velocidadeKmh),
                    velocidadeKmh,
                    "A velocidade em km/h deve ser um número finito maior que zero.");
            }

            return (3.6 * distanciaMetros) / velocidadeKmh;
        }
    }
}

