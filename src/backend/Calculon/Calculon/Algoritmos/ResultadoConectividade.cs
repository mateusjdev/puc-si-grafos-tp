namespace Calculon.Algoritmos
{
    /// <summary>
    /// Resultado da verificação de conectividade entre dois vértices
    /// (pontos de interesse) usando busca em profundidade (DFS).
    /// </summary>
    public class ResultadoConectividade : Resultado
    {
        /// <summary>Vértice de partida da verificação.</summary>
        public long Origem { get; private set; }

        /// <summary>Vértice de destino verificado.</summary>
        public long Destino { get; private set; }

        /// <summary>
        /// Indica se existe conectividade entre <see cref="Origem"/> e
        /// <see cref="Destino"/> segundo o critério solicitado (direcionado ou
        /// bidirecional).
        /// </summary>
        public bool Conectado { get; private set; }

        /// <summary>
        /// Indica se a verificação exigiu alcançabilidade nos dois sentidos
        /// (<c>origem -&gt; destino</c> e <c>destino -&gt; origem</c>).
        /// </summary>
        public bool Bidirecional { get; private set; }

        /// <summary>
        /// Sequência de vértices efetivamente visitados na travessia DFS
        /// principal a partir de <see cref="Origem"/> até alcançar
        /// <see cref="Destino"/> (ou esgotar o componente alcançável).
        /// </summary>
        public IReadOnlyList<long> OrdemVisitacao { get; private set; }

        public ResultadoConectividade(
            long origem,
            long destino,
            bool conectado,
            bool bidirecional,
            IReadOnlyList<long> ordemVisitacao)
        {
            Origem = origem;
            Destino = destino;
            Conectado = conectado;
            Bidirecional = bidirecional;
            OrdemVisitacao = ordemVisitacao;
        }
    }
}
