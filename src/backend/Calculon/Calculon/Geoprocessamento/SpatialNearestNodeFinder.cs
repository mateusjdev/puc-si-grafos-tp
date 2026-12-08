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
        private readonly object _kdTreeSync = new();
        private KdTree? _kdTree;
        private int _verticesIndexados = -1;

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

            lock (_kdTreeSync)
            {
                int totalVertices = _grafo.TotalVertices;
                if (_kdTree is null || _verticesIndexados != totalVertices)
                {
                    List<Vertice> vertices = _grafo.ObterVertices();
                    _kdTree = new KdTree(vertices);
                    _verticesIndexados = totalVertices;
                }

                return _kdTree.FindNearest(coordenada);
            }
        }
    }
}
