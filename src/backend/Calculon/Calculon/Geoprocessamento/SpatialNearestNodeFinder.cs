using Calculon.Core;

namespace Calculon.Geoprocessamento
{
    /// <summary>
    /// Localiza o vértice do grafo geograficamente mais próximo de uma coordenada
    /// clicada pelo usuário, garantindo antes o carregamento do bloco correspondente.
    /// </summary>
    public class SpatialNearestNodeFinder
    {
        private readonly Grafo _grafo;
        private readonly ChunkLoader _cl;

        public SpatialNearestNodeFinder(Grafo grafo, ChunkLoader chunkLoader)
        {
            ArgumentNullException.ThrowIfNull(grafo);
            ArgumentNullException.ThrowIfNull(chunkLoader);

            _grafo = grafo;
            _cl = chunkLoader;
        }

        /// <summary>
        /// Carrega o chunk correspondente à <paramref name="coordenada"/> e retorna o vértice
        /// com menor distância geodésica via fórmula de Haversine (<c>R = 6.371.000 m</c>),
        /// ou <c>null</c> se não houver vértices disponíveis no grafo.
        /// </summary>
        public Vertice? FindNearest(Coordenadas coordenada)
        {
            ArgumentNullException.ThrowIfNull(coordenada);

            _cl.EnsureLoaded(coordenada);

            Vertice? maisProximo = null;
            double menorDistancia = double.PositiveInfinity;

            foreach (Vertice vertice in _grafo.ObterVertices())
            {
                double distancia = CalculoGeodesico.CalcularDistanciaHaversineMetros(
                    coordenada.Latitude,
                    coordenada.Longitude,
                    vertice.Latitude,
                    vertice.Longitude);

                if (distancia < menorDistancia)
                {
                    menorDistancia = distancia;
                    maisProximo = vertice;
                }
            }

            return maisProximo;
        }
    }
}
