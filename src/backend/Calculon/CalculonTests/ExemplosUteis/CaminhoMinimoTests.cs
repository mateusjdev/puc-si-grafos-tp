using Calculon.Algoritmos;
using Calculon.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CalculonTests.Aulas
{
    [TestClass()]
    public class CaminhoMinimoTests
    {
        [TestMethod()]
        public void Aula13_Dijkstra()
        {
            var grafo = new Grafo();
            var a = new Vertice(0, -0, -0);
            var b = new Vertice(1, -0, -0);
            var c = new Vertice(2, -0, -0);
            var d = new Vertice(3, -0, -0);
            var e = new Vertice(4, -0, -0);
            var f = new Vertice(5, -0, -0);

            grafo.AdicionarVertice(a);
            grafo.AdicionarVertice(b);
            grafo.AdicionarVertice(c);
            grafo.AdicionarVertice(d);
            grafo.AdicionarVertice(e);
            grafo.AdicionarVertice(f);

            Aresta[] arestas = {
                new Aresta(c, a, 5, 0, 0, "Comun", 1),
                new Aresta(c, e, 1, 0, 0, "Comun", 1),
                new Aresta(a, b, 6, 0, 0, "Comun", 1),
                new Aresta(e, b, 1, 0, 0, "Comun", 1),
                new Aresta(e, f, 8, 0, 0, "Comun", 1),
                new Aresta(f, b, 5, 0, 0, "Comun", 1),
                new Aresta(b, d, 1, 0, 0, "Comun", 1),
                new Aresta(d, f, 1, 0, 0, "Comun", 1),
                new Aresta(f, a, 2, 0, 0, "Comun", 1)
            };
            foreach (var aresta in arestas)
            {
                grafo.AdicionarAresta(aresta);
            }
            var dijkstra = new DijkstraSolver(ETipoPeso.Distancia);
            var resultado = dijkstra.Executar(grafo, c.Id) as ResultadoCaminhoMinimo;
            Assert.IsNotNull(resultado);
            var caminhoAteF = string.Join(", ", resultado.CaminhoAte(f.Id));
            Assert.AreEqual(caminhoAteF, $"{c.Id}, {e.Id}, {b.Id}, {d.Id}, {f.Id}");
        }
    }
}
