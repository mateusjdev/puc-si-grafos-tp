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
        /// Calcula o caminho mínimo entre dois vértices usando o Dijkstra,
        /// otimizando por distância ou por tempo.
        /// </summary>
        public ResultadoCaminhoMinimo CalcularCaminho(
            Grafo g, long origem, long destino, ETipoPeso tipo)
        {
            IAlgoritmo algoritmo = new DijkstraSolver(tipo, destino);
            return (ResultadoCaminhoMinimo)algoritmo.Executar(g, origem);
        }

        /// <summary>
        /// Resolve uma rota que parte de <paramref name="origem"/> e visita
        /// todos os <paramref name="pois"/>, usando a heurística do Vizinho Mais
        /// Próximo (<see cref="VrpTspOptimizer"/>). Se
        /// <paramref name="retornarAOrigem"/> for verdadeiro, fecha o circuito.
        /// </summary>
        public ResultadoRota ResolverRota(
            Grafo g, long origem, IReadOnlyList<long> pois, ETipoPeso tipo,
            bool retornarAOrigem = false)
        {
            IAlgoritmo algoritmo = new VrpTspOptimizer(tipo, pois, retornarAOrigem);
            return (ResultadoRota)algoritmo.Executar(g, origem);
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
