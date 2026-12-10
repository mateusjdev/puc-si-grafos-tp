namespace Calculon.Algoritmos
{
    /// <summary>
    /// Resultado de um problema de roteamento com múltiplos pontos (TSP/VRP).
    /// Guarda a ordem em que os pontos são visitados (<see cref="Ordem"/>) e o
    /// custo total acumulado do percurso (<see cref="CustoTotal"/>), no critério
    /// de peso (distância ou tempo) usado para resolvê-lo.
    /// </summary>
    public class ResultadoRota : Resultado
    {
        /// <summary>
        /// Sequência de vértices na ordem de visita, começando pela origem.
        /// Se a rota fecha o circuito, a origem também aparece no final.
        /// </summary>
        public IReadOnlyList<long> Ordem { get; private set; }

        /// <summary>
        /// Custo total do percurso: soma dos menores caminhos entre pontos
        /// consecutivos. É <see cref="double.PositiveInfinity"/> se algum ponto
        /// a visitar for inalcançável a partir dos anteriores.
        /// </summary>
        public double CustoTotal { get; private set; }

        public bool CicloNegativo { get; private set; }

        public ResultadoRota(IReadOnlyList<long> ordem, double custoTotal, bool cicloNegativo = false)
        {
            Ordem = ordem;
            CustoTotal = custoTotal;
            CicloNegativo = cicloNegativo;
        }
    }
}
