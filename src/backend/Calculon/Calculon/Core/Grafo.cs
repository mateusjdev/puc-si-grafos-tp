namespace Calculon.Core
{
    public class Grafo
    {
        private Dictionary<long, Vertice> vertices;
        private ListaDeAdjacencia listaAdjacencia;

        public Grafo()
        {
            vertices = new Dictionary<long, Vertice>();
            listaAdjacencia = new ListaDeAdjacencia();
        }

        public int TotalVertices => vertices.Count;

        public void AdicionarVertice(Vertice vertice)
        {
            if (!vertices.ContainsKey(vertice.Id))
            {
                vertices.Add(vertice.Id, vertice);
                listaAdjacencia.AdicionarVertice(vertice.Id);
            }
        }

        public void AdicionarAresta(Aresta aresta)
        {
            if (vertices.ContainsKey(aresta.Origem.Id) &&
                vertices.ContainsKey(aresta.Destino.Id))
            {
                listaAdjacencia.AdicionarAresta(aresta);
            }
        }

        public Vertice? ObterVertice(long id)
        {
            Vertice? vertice = null;

            if (vertices.ContainsKey(id))
            {
                vertice = vertices[id];
            }

            return vertice;
        }

        public List<Vertice> ObterVertices()
        {
            return new List<Vertice>(vertices.Values);
        }

        public List<Aresta> ObterArestas()
        {
            List<Aresta> arestas = new List<Aresta>();

            foreach (long id in vertices.Keys)
            {
                arestas.AddRange(
                    listaAdjacencia.ObterVizinhos(id)
                );
            }

            return arestas;
        }

        public List<Aresta> ObterVizinhos(long id)
        {
            return listaAdjacencia.ObterVizinhos(id);
        }
    }
}
