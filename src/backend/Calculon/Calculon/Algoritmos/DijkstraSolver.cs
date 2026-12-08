using Calculon.Core;

namespace Calculon.Algoritmos
{
    /// <summary>
    /// Algoritmo de Dijkstra para caminho mínimo com origem única, na
    /// formulação do <b>corte</b>: mantém o conjunto S dos vértices já
    /// resolvidos (distância definitiva) e, a cada passo, avança pela aresta
    /// mais barata do corte(S) — a fronteira entre S e o resto do grafo —
    /// trazendo o vértice da ponta de fora para dentro de S.
    ///
    /// Pré-condição: todos os pesos são não negativos — é isso que garante que,
    /// ao entrar em S, a distância do vértice já é definitiva. O tipo de peso
    /// (distância ou tempo) e um destino opcional para parada antecipada são
    /// informados no construtor.
    /// </summary>
    public class DijkstraSolver : IAlgoritmo
    {
        private readonly ETipoPeso tipoPeso;
        private readonly long? destino;
        private readonly MetricasProfiler? metricasProfiler;

        /// <param name="tipoPeso">Critério de otimização: distância ou tempo.</param>
        /// <param name="destino">
        /// Se informado, a busca encerra assim que o destino entra em S
        /// (parada antecipada). Se nulo, calcula a árvore completa a partir da origem.
        /// </param>
        public DijkstraSolver(
            ETipoPeso tipoPeso,
            long? destino = null,
            MetricasProfiler? metricasProfiler = null)
        {
            this.tipoPeso = tipoPeso;
            this.destino = destino;
            this.metricasProfiler = metricasProfiler;
        }

        public Resultado Executar(Grafo g, long origem)
        {
            if (g.ObterVertice(origem) == null)
            {
                throw new ArgumentException(
                    $"Vértice de origem {origem} não existe no grafo.",
                    nameof(origem));
            }

            using var medicao = metricasProfiler?.IniciarMedicao();
            var dist = new Dictionary<long, double>();
            var pred = new Dictionary<long, long>();

            List<Vertice> vertices = g.ObterVertices();
            int n = vertices.Count;
            var indice = new Dictionary<long, int>(n);
            for (int i = 0; i < n; i++)
            {
                indice[vertices[i].Id] = i;
            }

            var explorado = new bool[n];

            // Início: S = { origem }, com distância definitiva 0.
            dist[origem] = 0.0;
            explorado[indice[origem]] = true;
            metricasProfiler?.RegistrarVerticeVisitado();
            long ultimo = origem;

            // haFronteira fica falso quando o corte esvazia (todos os vértices
            // alcançáveis já entraram em S). O destino (se houver) que entra em
            // S encerra a busca por parada antecipada.
            bool haFronteira = true;
            while (haFronteira && !(destino.HasValue && ultimo == destino.Value))
            {
                // Procura a aresta mais barata do corte(S): aquelas que saem de
                // um vértice de S para um vértice fora de S. A estimativa de uma
                // aresta (v, w) é dist[v] (definitiva) + peso(v, w).
                long melhorV = -1;
                long melhorW = -1;
                double melhorEstimativa = double.PositiveInfinity;
                var melhorEstimativaPorVertice = new Dictionary<long, double>();

                for (int i = 0; i < n; i++)
                {
                    // Considera apenas os vértices que estão em S.
                    if (explorado[i])
                    {
                        long v = vertices[i].Id;
                        double distV = dist[v];

                        foreach (Aresta aresta in g.ObterVizinhos(v))
                        {
                            metricasProfiler?.RegistrarArestaExplorada();
                            double peso = aresta.GetPeso(tipoPeso);

                            if (peso < 0)
                            {
                                throw new InvalidOperationException(
                                    "Dijkstra não admite pesos negativos " +
                                    $"(aresta {aresta.Origem.Id} -> {aresta.Destino.Id}).");
                            }

                            long w = aresta.Destino.Id;

                            // Só arestas que saem de S para fora de S são do corte.
                            if (!explorado[indice[w]])
                            {
                                double estimativa = distV + peso;
                                if (!melhorEstimativaPorVertice.TryGetValue(w, out double estimativaAnterior) ||
                                    estimativa < estimativaAnterior)
                                {
                                    melhorEstimativaPorVertice[w] = estimativa;
                                    metricasProfiler?.RegistrarRelaxamentoBemSucedido();
                                }

                                if (estimativa < melhorEstimativa)
                                {
                                    melhorEstimativa = estimativa;
                                    melhorV = v;
                                    melhorW = w;
                                }
                            }
                        }
                    }
                }

                if (melhorW == -1)
                {
                    // Corte vazio: todos os vértices alcançáveis já estão em S.
                    haFronteira = false;
                }
                else
                {
                    // O vértice da ponta de fora entra em S: como os pesos são não
                    // negativos, nenhum outro caminho até ele pode ser mais curto,
                    // então sua distância já é definitiva.
                    dist[melhorW] = melhorEstimativa;
                    pred[melhorW] = melhorV;
                    explorado[indice[melhorW]] = true;
                    metricasProfiler?.RegistrarVerticeVisitado();
                    ultimo = melhorW;
                }
            }

            return new ResultadoCaminhoMinimo(origem, dist, pred);
        }
    }
}
