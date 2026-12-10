namespace Calculon.Algoritmos
{
    /// <summary>
    /// Tipo base para o retorno de um algoritmo de roteamento.
    /// As especializações concretas são <see cref="ResultadoCaminhoMinimo"/>
    /// (Dijkstra), <see cref="ResultadoRota"/> (TSP/VRP) e
    /// <see cref="ResultadoConectividade"/> (DFS/conectividade).
    /// </summary>
    public abstract class Resultado
    {
    }
}
