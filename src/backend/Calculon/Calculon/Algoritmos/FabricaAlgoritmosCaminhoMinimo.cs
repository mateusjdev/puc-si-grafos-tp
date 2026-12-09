using Calculon.Core;

namespace Calculon.Algoritmos
{
    internal static class FabricaAlgoritmosCaminhoMinimo
    {
        public static IAlgoritmo Criar(
            ETipoPeso tipoPeso,
            ETipoAlgoritmoCaminhoMinimo tipoAlgoritmo,
            long? destino = null,
            MetricasProfiler? metricasProfiler = null)
        {
            return tipoAlgoritmo switch
            {
                ETipoAlgoritmoCaminhoMinimo.Dijkstra => new DijkstraSolver(tipoPeso, destino, metricasProfiler),
                ETipoAlgoritmoCaminhoMinimo.BellmanFord => new BellmanFordSolver(tipoPeso, metricasProfiler),
                _ => throw new ArgumentOutOfRangeException(nameof(tipoAlgoritmo), tipoAlgoritmo, null)
            };
        }
    }
}
