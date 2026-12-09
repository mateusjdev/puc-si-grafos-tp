using Calculon.Core;

namespace Calculon.Algoritmos
{
    /// <summary>
    /// Resolve rotas com múltiplos pontos de interesse (TSP/VRP) pela heurística
    /// do Vizinho Mais Próximo (Nearest Neighbor): partindo da origem, visita
    /// sempre o POI ainda não visitado mais próximo, medindo a proximidade pelos
    /// menores caminhos no critério de peso e algoritmo escolhidos.
    ///
    /// É uma heurística: entrega uma rota boa rapidamente, mas não garante a
    /// ótima — o TSP exato é NP-difícil. Os POIs a visitar e o critério de peso
    /// são informados no construtor; a origem chega em <see cref="Executar"/>.
    /// </summary>
    public class VrpTspOptimizer : IAlgoritmo
    {
        private readonly ETipoPeso tipoPeso;
        private readonly IReadOnlyList<long> pois;
        private readonly bool retornarAOrigem;
        private readonly ETipoAlgoritmoCaminhoMinimo algoritmo;
        private readonly MetricasProfiler? metricasProfiler;

        /// <param name="tipoPeso">Critério de otimização: distância ou tempo.</param>
        /// <param name="pois">Pontos de interesse a visitar (além da origem).</param>
        /// <param name="retornarAOrigem">
        /// Se verdadeiro, a rota fecha o circuito retornando ao ponto de partida.
        /// </param>
        public VrpTspOptimizer(
            ETipoPeso tipoPeso,
            IReadOnlyList<long> pois,
            bool retornarAOrigem = false,
            ETipoAlgoritmoCaminhoMinimo algoritmo = ETipoAlgoritmoCaminhoMinimo.Dijkstra,
            MetricasProfiler? metricasProfiler = null)
        {
            this.tipoPeso = tipoPeso;
            this.pois = pois;
            this.retornarAOrigem = retornarAOrigem;
            this.algoritmo = algoritmo;
            this.metricasProfiler = metricasProfiler;
        }

        public Resultado Executar(Grafo g, long origem)
        {
            // Pontos que ainda faltam visitar (ignora duplicatas e a própria origem).
            var naoVisitados = new HashSet<long>(pois);
            naoVisitados.Remove(origem);

            var ordem = new List<long> { origem };
            double custoTotal = 0.0;
            long atual = origem;

            // rotaViavel fica falso quando não há mais POI alcançável a partir do
            // ponto atual — aí a rota não pode ser completada.
            bool rotaViavel = true;

            // A cada passo, um caminho mínimo a partir do ponto atual dá a
            // distância a todos os POIs restantes; escolhemos o mais próximo.
            while (rotaViavel && naoVisitados.Count > 0)
            {
                var r = (ResultadoCaminhoMinimo)FabricaAlgoritmosCaminhoMinimo
                    .Criar(tipoPeso, algoritmo, metricasProfiler: metricasProfiler)
                    .Executar(g, atual);

                if (r.CicloNegativo)
                {
                    return new ResultadoRota(ordem, double.PositiveInfinity, cicloNegativo: true);
                }

                long proximo = -1;
                double menor = double.PositiveInfinity;

                foreach (long poi in naoVisitados)
                {
                    double d = r.DistanciaAte(poi);
                    if (d < menor)
                    {
                        menor = d;
                        proximo = poi;
                    }
                }

                if (proximo == -1)
                {
                    // Nenhum dos POIs restantes é alcançável a partir do ponto
                    // atual: registra custo infinito e encerra a busca.
                    custoTotal = double.PositiveInfinity;
                    foreach (long poi in naoVisitados)
                    {
                        ordem.Add(poi);
                    }
                    rotaViavel = false;
                }
                else
                {
                    custoTotal += menor;
                    ordem.Add(proximo);
                    naoVisitados.Remove(proximo);
                    atual = proximo;
                }
            }

            // Fecha o circuito voltando ao ponto de partida, se solicitado.
            if (retornarAOrigem && atual != origem)
            {
                var r = (ResultadoCaminhoMinimo)FabricaAlgoritmosCaminhoMinimo
                    .Criar(tipoPeso, algoritmo, origem, metricasProfiler)
                    .Executar(g, atual);
                if (r.CicloNegativo)
                {
                    return new ResultadoRota(ordem, double.PositiveInfinity, cicloNegativo: true);
                }

                custoTotal += r.DistanciaAte(origem);
                ordem.Add(origem);
            }

            return new ResultadoRota(ordem, custoTotal);
        }
    }
}
