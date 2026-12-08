using Calculon.Core;

namespace Calculon.Algoritmos
{
    /// <summary>
    /// Orquestrador dos algoritmos de roteamento. Serve de ponto único de
    /// entrada para quem consome o motor (ex.: o Controller da API): recebe o
    /// pedido, seleciona a estratégia adequada (via <see cref="IAlgoritmo"/>),
    /// executa e devolve o <see cref="Resultado"/>.
    ///
    /// Também constrói a matriz de distâncias entre POIs, usada pelo
    /// VrpTspOptimizer (Tarefa futura) para resolver rotas multi-ponto.
    /// </summary>
    public class MotorDeAlgoritmos
    {
        /// <summary>
        /// Verifica a conectividade entre <paramref name="origem"/> e
        /// <paramref name="destino"/> via busca em profundidade (DFS).
        /// </summary>
        public ResultadoConectividade VerificarConectividade(
            Grafo g, long origem, long destino, bool bidirecional = false)
        {
            IAlgoritmo algoritmo = new DfsConectividade(destino, bidirecional);
            return (ResultadoConectividade)algoritmo.Executar(g, origem);
        }

        /// <summary>
        /// Calcula o caminho mínimo entre dois vértices usando Dijkstra ou
        /// Bellman-Ford, otimizando por distância ou por tempo. Executa
        /// pré-checagem de conectividade por DFS antes de acionar o algoritmo.
        /// </summary>
        public ResultadoCaminhoMinimo CalcularCaminho(
            Grafo g, long origem, long destino, ETipoPeso tipo,
            ETipoAlgoritmoCaminhoMinimo algoritmo = ETipoAlgoritmoCaminhoMinimo.Dijkstra,
            MetricasProfiler? metricasProfiler = null)
        {
            var conectividade = VerificarConectividade(g, origem, destino);
            if (!conectividade.Conectado)
            {
                return new ResultadoCaminhoMinimo(
                    origem,
                    new Dictionary<long, double> { [origem] = 0.0 },
                    new Dictionary<long, long>());
            }

            IAlgoritmo solver = FabricaAlgoritmosCaminhoMinimo.Criar(
                tipo,
                algoritmo,
                destino,
                metricasProfiler);
            return (ResultadoCaminhoMinimo)solver.Executar(g, origem);
        }

        /// <summary>
        /// Resolve uma rota que parte de <paramref name="origem"/> e visita
        /// todos os <paramref name="pois"/>, usando a heurística do Vizinho Mais
        /// Próximo (<see cref="VrpTspOptimizer"/>). Se
        /// <paramref name="retornarAOrigem"/> for verdadeiro, fecha o circuito.
        /// Executa pré-checagem de conectividade por DFS para cada POI.
        /// </summary>
        public ResultadoRota ResolverRota(
            Grafo g, long origem, IReadOnlyList<long> pois, ETipoPeso tipo,
            bool retornarAOrigem = false,
            ETipoAlgoritmoCaminhoMinimo algoritmo = ETipoAlgoritmoCaminhoMinimo.Dijkstra,
            MetricasProfiler? metricasProfiler = null)
        {
            var poisUnicos = new List<long>();
            var vistos = new HashSet<long> { origem };
            foreach (long poi in pois)
            {
                if (vistos.Add(poi))
                {
                    poisUnicos.Add(poi);
                }
            }

            foreach (long poi in poisUnicos)
            {
                if (!VerificarConectividade(g, origem, poi, bidirecional: retornarAOrigem).Conectado)
                {
                    var ordemInviavel = new List<long> { origem };
                    ordemInviavel.AddRange(poisUnicos);
                    return new ResultadoRota(ordemInviavel, double.PositiveInfinity);
                }
            }

            IAlgoritmo solver = new VrpTspOptimizer(tipo, pois, retornarAOrigem, algoritmo, metricasProfiler);
            return (ResultadoRota)solver.Executar(g, origem);
        }

        /// <summary>
        /// Monta a matriz de distâncias (menor custo) entre todos os pares de
        /// POIs informados, executando o Dijkstra a partir de cada um.
        /// <para>
        /// A posição <c>matriz[i][j]</c> é o custo mínimo de <c>pois[i]</c> até
        /// <c>pois[j]</c>; a diagonal é 0 e pares inalcançáveis ficam com
        /// <see cref="double.PositiveInfinity"/>.
        /// </para>
        /// </summary>
        public double[][] MatrizDistancias(
            Grafo g, IReadOnlyList<long> pois, ETipoPeso tipo)
        {
            int n = pois.Count;
            var matriz = new double[n][];

            for (int i = 0; i < n; i++)
            {
                matriz[i] = new double[n];

                // Um único Dijkstra a partir de pois[i] já dá a distância a
                // todos os outros POIs (origem única).
                var solver = new DijkstraSolver(tipo);
                var r = (ResultadoCaminhoMinimo)solver.Executar(g, pois[i]);

                for (int j = 0; j < n; j++)
                {
                    matriz[i][j] = r.DistanciaAte(pois[j]);
                }
            }

            return matriz;
        }
    }
}
