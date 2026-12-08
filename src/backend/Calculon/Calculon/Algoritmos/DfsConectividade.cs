using Calculon.Core;

namespace Calculon.Algoritmos
{
    /// <summary>
    /// Verifica a conectividade entre um vértice de origem e um vértice de
    /// destino utilizando Busca em Profundidade (DFS — <i>Depth-First Search</i>)
    /// iterativa sobre a lista de adjacência do grafo.
    ///
    /// Por padrão, valida alcançabilidade direcionada (<c>origem -&gt; destino</c>),
    /// respeitando o sentido das vias (<c>oneway</c>). Quando
    /// <see cref="bidirecional"/> é verdadeiro, exige também o caminho de volta
    /// (<c>destino -&gt; origem</c>).
    /// </summary>
    public class DfsConectividade : IAlgoritmo
    {
        private readonly long destino;
        private readonly bool bidirecional;

        /// <param name="destino">Vértice de interesse que se deseja alcançar.</param>
        /// <param name="bidirecional">
        /// Se verdadeiro, exige alcançabilidade nos dois sentidos
        /// (<c>origem -&gt; destino</c> e <c>destino -&gt; origem</c>).
        /// </param>
        public DfsConectividade(long destino, bool bidirecional = false)
        {
            this.destino = destino;
            this.bidirecional = bidirecional;
        }

        public Resultado Executar(Grafo g, long origem)
        {
            ArgumentNullException.ThrowIfNull(g);

            if (g.ObterVertice(origem) == null)
            {
                throw new ArgumentException(
                    $"Vértice de origem {origem} não existe no grafo.",
                    nameof(origem));
            }

            if (origem == destino)
            {
                return new ResultadoConectividade(
                    origem,
                    destino,
                    conectado: true,
                    bidirecional,
                    new List<long> { origem });
            }

            if (g.ObterVertice(destino) == null)
            {
                return new ResultadoConectividade(
                    origem,
                    destino,
                    conectado: false,
                    bidirecional,
                    new List<long>());
            }

            var ordemVisitacao = new List<long>();
            bool alcancouDestino = ExecutarDfs(g, origem, destino, ordemVisitacao);

            bool conectado = alcancouDestino;
            if (conectado && bidirecional)
            {
                conectado = ExecutarDfs(g, destino, origem, ordemVisitacao: null);
            }

            return new ResultadoConectividade(
                origem,
                destino,
                conectado,
                bidirecional,
                ordemVisitacao);
        }

        /// <summary>
        /// Executa uma DFS iterativa de <paramref name="inicio"/> buscando
        /// <paramref name="alvo"/>, com parada antecipada ao encontrá-lo.
        /// Usa pilha explícita para evitar estouro de pilha em grafos viários grandes.
        /// </summary>
        private static bool ExecutarDfs(
            Grafo g,
            long inicio,
            long alvo,
            List<long>? ordemVisitacao)
        {
            var pilha = new Stack<long>();
            var visitados = new HashSet<long>();
            pilha.Push(inicio);

            while (pilha.Count > 0)
            {
                long atual = pilha.Pop();
                if (!visitados.Add(atual))
                {
                    continue;
                }

                ordemVisitacao?.Add(atual);

                if (atual == alvo)
                {
                    return true;
                }

                List<Aresta> vizinhos = g.ObterVizinhos(atual);

                // Empilha de trás para frente para manter a ordem natural da lista de adjacência.
                for (int i = vizinhos.Count - 1; i >= 0; i--)
                {
                    long proximo = vizinhos[i].Destino.Id;
                    if (!visitados.Contains(proximo))
                    {
                        pilha.Push(proximo);
                    }
                }
            }

            return false;
        }
    }
}
