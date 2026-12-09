using Calculon.Core;

namespace Calculon.Algoritmos
{
    /// <summary>
    /// Algoritmo de Bellman-Ford para caminhos mínimos a partir de uma origem.
    /// Aceita pesos negativos, encerra quando uma passagem não altera as
    /// distâncias e sinaliza ciclos negativos alcançáveis pela origem.
    /// </summary>
    public class BellmanFordSolver : IAlgoritmo
    {
        private readonly ETipoPeso tipoPeso;
        private readonly MetricasProfiler? metricasProfiler;

        public BellmanFordSolver(ETipoPeso tipoPeso, MetricasProfiler? metricasProfiler = null)
        {
            this.tipoPeso = tipoPeso;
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
            List<Vertice> vertices = g.ObterVertices();
            List<Aresta> arestas = g.ObterArestas();
            var dist = new Dictionary<long, double> { [origem] = 0.0 };
            var pred = new Dictionary<long, long>();

            for (int passagem = 1; passagem < vertices.Count; passagem++)
            {
                bool houveAtualizacao = false;
                var verticesVisitadosNaPassagem = new HashSet<long>();

                foreach (Aresta aresta in arestas)
                {
                    if (!dist.TryGetValue(aresta.Origem.Id, out double distanciaOrigem))
                    {
                        continue;
                    }

                    if (verticesVisitadosNaPassagem.Add(aresta.Origem.Id))
                    {
                        metricasProfiler?.RegistrarVerticeVisitado();
                    }

                    metricasProfiler?.RegistrarArestaExplorada();
                    double candidata = distanciaOrigem + aresta.GetPeso(tipoPeso);
                    if (!dist.TryGetValue(aresta.Destino.Id, out double distanciaAtual) ||
                        candidata < distanciaAtual)
                    {
                        dist[aresta.Destino.Id] = candidata;
                        pred[aresta.Destino.Id] = aresta.Origem.Id;
                        metricasProfiler?.RegistrarRelaxamentoBemSucedido();
                        houveAtualizacao = true;
                    }
                }

                if (!houveAtualizacao)
                {
                    break;
                }
            }

            bool cicloNegativo = false;
            var verticesVisitadosNaDeteccao = new HashSet<long>();
            foreach (Aresta aresta in arestas)
            {
                if (!dist.TryGetValue(aresta.Origem.Id, out double distanciaOrigem))
                {
                    continue;
                }

                if (verticesVisitadosNaDeteccao.Add(aresta.Origem.Id))
                {
                    metricasProfiler?.RegistrarVerticeVisitado();
                }

                metricasProfiler?.RegistrarArestaExplorada();
                if (!dist.TryGetValue(aresta.Destino.Id, out double distanciaAtual) ||
                    distanciaOrigem + aresta.GetPeso(tipoPeso) < distanciaAtual)
                {
                    cicloNegativo = true;
                    break;
                }
            }

            return new ResultadoCaminhoMinimo(origem, dist, pred, cicloNegativo);
        }
    }
}
