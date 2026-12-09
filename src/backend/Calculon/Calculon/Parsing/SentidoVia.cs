namespace Calculon.Parsing
{
    /// <summary>
    /// Representa o sentido de circulação resolvido a partir das tags viárias do OpenStreetMap.
    /// </summary>
    public enum SentidoVia
    {
        /// <summary>
        /// Via de mão dupla: gera arestas nos dois sentidos (<c>origem -&gt; destino</c> e <c>destino -&gt; origem</c>).
        /// </summary>
        MaoDupla,

        /// <summary>
        /// Via de mão única no sentido direto da sequência de pontos do <c>LineString</c>.
        /// </summary>
        MaoUnicaDireta,

        /// <summary>
        /// Via de mão única no sentido inverso da sequência de pontos do <c>LineString</c> (<c>oneway=-1</c>).
        /// </summary>
        MaoUnicaReversa
    }
}

