using Calculon.Core;

namespace Calculon.Algoritmos
{
    /// <summary>
    /// Algoritmo de Dijkstra para caminho mínimo com origem única, usando uma
    /// fila de prioridade (min-heap). Pré-condição: todos os pesos são não
    /// negativos. O tipo de peso (distância ou tempo) e um destino opcional
    /// para parada antecipada são informados no construtor.
    /// </summary>
    public class DijkstraSolver : IAlgoritmo
    {
        private readonly ETipoPeso tipoPeso;
        private readonly long? destino;

        /// <param name="tipoPeso">Critério de otimização: distância ou tempo.</param>
        /// <param name="destino">
        /// Se informado, a busca encerra assim que o destino é fixado
        /// (parada antecipada). Se nulo, calcula a árvore completa a partir da origem.
        /// </param>
        public DijkstraSolver(ETipoPeso tipoPeso, long? destino = null)
        {
            this.tipoPeso = tipoPeso;
            this.destino = destino;
        }

        public Resultado Executar(Grafo g, long origem)
        {
            if (g.ObterVertice(origem) == null)
            {
                throw new ArgumentException(
                    $"Vértice de origem {origem} não existe no grafo.",
                    nameof(origem));
            }

            var dist = new Dictionary<long, double>();
            var pred = new Dictionary<long, long>();
            var fixados = new HashSet<long>();

            // Min-heap: elemento = id do vértice, prioridade = estimativa de distância.
            var fila = new PriorityQueue<long, double>();

            dist[origem] = 0.0;
            fila.Enqueue(origem, 0.0);

            while (fila.Count > 0)
            {
                long u = fila.Dequeue();

                // Entradas obsoletas (sem decrease-key): ignora quem já foi fixado.
                if (!fixados.Add(u))
                {
                    continue;
                }

                // Parada antecipada: o destino já tem distância definitiva.
                if (destino.HasValue && u == destino.Value)
                {
                    break;
                }

                double distU = dist[u];

                foreach (Aresta aresta in g.ObterVizinhos(u))
                {
                    double peso = aresta.GetPeso(tipoPeso);

                    if (peso < 0)
                    {
                        throw new InvalidOperationException(
                            "Dijkstra não admite pesos negativos " +
                            $"(aresta {aresta.Origem.Id} -> {aresta.Destino.Id}).");
                    }

                    long v = aresta.Destino.Id;
                    double novaDist = distU + peso;

                    // Relaxação: encontrou caminho mais curto até v.
                    if (!dist.TryGetValue(v, out double distV) || novaDist < distV)
                    {
                        dist[v] = novaDist;
                        pred[v] = u;
                        fila.Enqueue(v, novaDist);
                    }
                }
            }

            return new ResultadoCaminhoMinimo(origem, dist, pred);
        }
    }
}
