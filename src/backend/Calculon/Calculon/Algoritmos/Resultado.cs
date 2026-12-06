namespace Calculon.Algoritmos
{
    /// <summary>
    /// Tipo base para o retorno de um algoritmo de roteamento.
    /// As especializações concretas são <see cref="ResultadoCaminhoMinimo"/>
    /// (Dijkstra) e <see cref="ResultadoRota"/> (TSP/VRP).
    /// </summary>
    public abstract class Resultado
    {
    }
}
