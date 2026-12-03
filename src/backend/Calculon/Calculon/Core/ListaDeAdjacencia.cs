namespace Calculon.Core
{
    public class ListaDeAdjacencia
    {
        private Dictionary<long, List<Aresta>> adjacencias;

        public ListaDeAdjacencia()
        {
            adjacencias = new Dictionary<long, List<Aresta>>();
        }

        public void AdicionarVertice(long id)
        {
            if (!adjacencias.ContainsKey(id))
            {
                adjacencias.Add(id, new List<Aresta>());
            }
        }

        public void AdicionarAresta(Aresta aresta)
        {
            long idOrigem = aresta.Origem.Id;

            if (adjacencias.ContainsKey(idOrigem))
            {
                adjacencias[idOrigem].Add(aresta);
            }
        }

        public List<Aresta> ObterVizinhos(long id)
        {
            List<Aresta> vizinhos = new List<Aresta>();

            if (adjacencias.ContainsKey(id))
            {
                vizinhos = new List<Aresta>(adjacencias[id]);
            }

            return vizinhos;
        }
    }
}
