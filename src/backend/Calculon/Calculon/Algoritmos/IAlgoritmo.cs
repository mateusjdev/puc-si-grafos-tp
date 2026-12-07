using Calculon.Core;

namespace Calculon.Algoritmos
{
    /// <summary>
    /// Contrato comum dos algoritmos de roteamento (padrão Strategy).
    /// Cada implementação recebe o grafo e um vértice de origem e devolve um
    /// <see cref="Resultado"/> especializado. Parâmetros adicionais (destino,
    /// POIs, tipo de peso) são informados no construtor de cada algoritmo.
    /// </summary>
    public interface IAlgoritmo
    {
        Resultado Executar(Grafo g, long origem);
    }
}
