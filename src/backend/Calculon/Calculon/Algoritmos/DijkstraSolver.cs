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
    /// O corte não é recalculado do zero a cada passo. Para cada vértice w
    /// fora de S guarda-se a aresta mais barata do corte que chega nele
    /// (<c>estimativa[w]</c> = dist[v] + peso(v, w), vinda de <c>origemCorte[w]</c>).
    /// Quando um vértice u entra em S, o corte só muda nas arestas de u:
    /// as que chegam em u deixam o corte e as que saem de u para fora de S
    /// entram nele. Por isso basta examinar as arestas de u.
    ///
    /// Custo: cada aresta é examinada uma única vez (quando sua origem entra
    /// em S) e a escolha da aresta mais barata percorre só a fronteira, o que
    /// dá O(V² + E) no pior caso, contra O(V · (V + E)) da versão que varre
    /// todo o S a cada passo.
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

            List<Vertice> vertices = g.ObterVertices();
            int n = vertices.Count;
            var indice = new Dictionary<long, int>(n);
            for (int i = 0; i < n; i++)
            {
                indice[vertices[i].Id] = i;
            }

            // Resultado: só os vértices de S (distância definitiva).
            var dist = new Dictionary<long, double>();
            var pred = new Dictionary<long, long>();

            // Corte(S) guardado por vértice de fora de S.
            var explorado = new bool[n];
            var estimativa = new double[n];   // menor dist[v] + peso(v, w) entre as arestas do corte que chegam em w
            var origemCorte = new long[n];    // o v dessa aresta (vira pred[w] quando w entra em S)
            for (int i = 0; i < n; i++)
            {
                estimativa[i] = double.PositiveInfinity;
            }

            // Fronteira: vértices fora de S que recebem ao menos uma aresta do corte.
            var fronteira = new List<int>();

            // Início: a origem é a primeira a entrar em S, com distância 0.
            int iOrigem = indice[origem];
            estimativa[iOrigem] = 0.0;
            fronteira.Add(iOrigem);

            // O laço termina quando o corte esvazia (fronteira vazia: todos os
            // vértices alcançáveis já estão em S) ou, se houver destino, quando
            // ele entra em S (parada antecipada).
            bool chegouAoDestino = false;
            while (fronteira.Count > 0 && !chegouAoDestino)
            {
                // 1) Aresta mais barata do corte = menor estimativa da fronteira.
                int pos = 0;
                for (int k = 1; k < fronteira.Count; k++)
                {
                    if (estimativa[fronteira[k]] < estimativa[fronteira[pos]])
                    {
                        pos = k;
                    }
                }
                int iu = fronteira[pos];
                fronteira[pos] = fronteira[fronteira.Count - 1];
                fronteira.RemoveAt(fronteira.Count - 1);

                // 2) O vértice da ponta de fora entra em S: como os pesos são não
                // negativos, nenhum outro caminho até ele pode ser mais curto,
                // então sua distância já é definitiva.
                long u = vertices[iu].Id;
                double distU = estimativa[iu];
                explorado[iu] = true;
                metricasProfiler?.RegistrarVerticeVisitado();
                dist[u] = distU;
                if (iu != iOrigem)
                {
                    pred[u] = origemCorte[iu];
                }

                // Parada antecipada: o destino acabou de entrar em S.
                chegouAoDestino = destino.HasValue && u == destino.Value;

                // 3) Atualiza o corte: só as arestas que saem de u mudam
                // (desnecessário se a busca já terminou no destino).
                if (!chegouAoDestino)
                {
                    foreach (Aresta aresta in g.ObterVizinhos(u))
                    {
                        metricasProfiler?.RegistrarArestaExplorada();
                        double peso = aresta.GetPeso(tipoPeso);

                        if (peso < 0)
                        {
                            throw new InvalidOperationException(
                                "Dijkstra não admite pesos negativos " +
                                $"(aresta {aresta.Origem.Id} -> {aresta.Destino.Id}).");
                        }

                        int iw = indice[aresta.Destino.Id];

                        // Só arestas que vão para fora de S fazem parte do corte.
                        if (!explorado[iw])
                        {
                            double nova = distU + peso;
                            if (nova < estimativa[iw])
                            {
                                if (double.IsPositiveInfinity(estimativa[iw]))
                                {
                                    fronteira.Add(iw);   // primeira aresta do corte que chega em w
                                }
                                estimativa[iw] = nova;
                                origemCorte[iw] = u;
                                metricasProfiler?.RegistrarRelaxamentoBemSucedido();
                            }
                        }
                    }
                }
            }

            return new ResultadoCaminhoMinimo(origem, dist, pred);
        }
    }
}
