namespace Calculon.Algoritmos
{
    /// <summary>
    /// Resultado de um algoritmo de caminho mínimo com origem única.
    /// Guarda, para cada vértice alcançável, a menor distância a partir da
    /// origem (<see cref="Dist"/>) e o predecessor no caminho (<see cref="Pred"/>),
    /// que juntos formam a árvore de caminhos mínimos.
    /// </summary>
    public class ResultadoCaminhoMinimo : Resultado
    {
        /// <summary>Vértice de origem (raiz da árvore de caminhos mínimos).</summary>
        public long Origem { get; private set; }

        /// <summary>
        /// Menor distância da origem até cada vértice alcançável.
        /// Um vértice ausente é inalcançável a partir da origem (equivale a ∞).
        /// </summary>
        public IReadOnlyDictionary<long, double> Dist { get; private set; }

        /// <summary>
        /// Predecessor de cada vértice no caminho mínimo. A origem não possui
        /// predecessor, portanto não aparece como chave.
        /// </summary>
        public IReadOnlyDictionary<long, long> Pred { get; private set; }

        /// <summary>
        /// Indica a existência de ciclo de custo negativo alcançável. Sempre
        /// <c>false</c> no Dijkstra; o campo existe para uso do Bellman-Ford.
        /// </summary>
        public bool CicloNegativo { get; private set; }

        public ResultadoCaminhoMinimo(
            long origem,
            IReadOnlyDictionary<long, double> dist,
            IReadOnlyDictionary<long, long> pred,
            bool cicloNegativo = false)
        {
            Origem = origem;
            Dist = dist;
            Pred = pred;
            CicloNegativo = cicloNegativo;
        }

        /// <summary>
        /// Distância da origem até <paramref name="destino"/>, ou
        /// <see cref="double.PositiveInfinity"/> se o destino for inalcançável.
        /// </summary>
        public double DistanciaAte(long destino)
        {
            return Dist.TryGetValue(destino, out double d)
                ? d
                : double.PositiveInfinity;
        }

        /// <summary>
        /// Reconstrói o caminho mínimo da origem até <paramref name="destino"/>,
        /// seguindo os predecessores de trás para frente. Retorna a sequência de
        /// vértices da origem ao destino, ou uma lista vazia se o destino for
        /// inalcançável.
        /// </summary>
        public List<long> CaminhoAte(long destino)
        {
            var caminho = new List<long>();

            if (CicloNegativo)
            {
                return caminho;
            }

            // Destino inalcançável (e diferente da própria origem).
            if (destino != Origem && !Pred.ContainsKey(destino))
            {
                return caminho;
            }

            long atual = destino;
            caminho.Add(atual);

            while (atual != Origem)
            {
                atual = Pred[atual];
                caminho.Add(atual);
            }

            caminho.Reverse();
            return caminho;
        }
    }
}
