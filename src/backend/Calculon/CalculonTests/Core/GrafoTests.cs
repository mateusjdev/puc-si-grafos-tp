using Microsoft.VisualStudio.TestTools.UnitTesting;
using Calculon.Core;

namespace Calculon.Core.Tests
{
    [TestClass()]
    public class GrafoTests
    {
        [TestMethod()]
        public void GrafoTest()
        {
            var grafo = new Grafo();

            Assert.AreEqual(0, grafo.ObterVertices().Count);
            Assert.AreEqual(0, grafo.ObterArestas().Count);
        }

        [TestMethod()]
        public void AdicionarVerticeTest()
        {
            var grafo = new Grafo();
            var vertice1 = new Vertice(1, -19.8594055, -43.9189307);
            var vertice1Duplicado = new Vertice(1, -20.0, -44.0);
            var vertice2 = new Vertice(2, -19.9227460, -43.9924033);

            grafo.AdicionarVertice(vertice1);
            grafo.AdicionarVertice(vertice2);
            grafo.AdicionarVertice(vertice1Duplicado);

            Assert.AreEqual(2, grafo.ObterVertices().Count);
            Assert.AreSame(vertice1, grafo.ObterVertice(1));
            Assert.AreSame(vertice2, grafo.ObterVertice(2));
        }

        [TestMethod()]
        public void AdicionarArestaTest()
        {
            var grafo = new Grafo();
            var vertice1 = new Vertice(1, -19.8594055, -43.9189307);
            var vertice2 = new Vertice(2, -19.9227460, -43.9924033);
            var verticeNaoAdicionado = new Vertice(3, -19.9300000, -43.9800000);

            grafo.AdicionarVertice(vertice1);
            grafo.AdicionarVertice(vertice2);

            var arestaValida = new Aresta(vertice1, vertice2, 13.7, 15.0, 60, "Rua", 1);
            var arestaOrigemInexistente = new Aresta(verticeNaoAdicionado, vertice2, 5.0, 6.0, 40, "Rua", 1);
            var arestaDestinoInexistente = new Aresta(vertice1, verticeNaoAdicionado, 5.0, 6.0, 40, "Rua", 1);

            grafo.AdicionarAresta(arestaValida);
            grafo.AdicionarAresta(arestaOrigemInexistente);
            grafo.AdicionarAresta(arestaDestinoInexistente);

            var arestas = grafo.ObterArestas();
            Assert.AreEqual(1, arestas.Count);
            Assert.AreSame(arestaValida, arestas[0]);
        }

        [TestMethod()]
        public void ObterVerticeTest()
        {
            var grafo = new Grafo();
            var vertice1 = new Vertice(1, -19.8594055, -43.9189307);
            grafo.AdicionarVertice(vertice1);

            Assert.AreSame(vertice1, grafo.ObterVertice(1));
            Assert.IsNull(grafo.ObterVertice(999));
        }

        [TestMethod()]
        public void ObterVerticesTest()
        {
            var grafo = new Grafo();
            var vertice1 = new Vertice(1, -19.8594055, -43.9189307);
            var vertice2 = new Vertice(2, -19.9227460, -43.9924033);

            grafo.AdicionarVertice(vertice1);
            grafo.AdicionarVertice(vertice2);

            var vertices = grafo.ObterVertices();
            Assert.AreEqual(2, vertices.Count);
            CollectionAssert.Contains(vertices, vertice1);
            CollectionAssert.Contains(vertices, vertice2);

            // Deve retornar uma cópia da coleção interna
            vertices.Clear();
            Assert.AreEqual(2, grafo.ObterVertices().Count);
        }

        [TestMethod()]
        public void ObterArestasTest()
        {
            var grafo = new Grafo();
            var vertice1 = new Vertice(1, -19.8594055, -43.9189307);
            var vertice2 = new Vertice(2, -19.9227460, -43.9924033);
            var vertice3 = new Vertice(3, -19.9300000, -43.9800000);

            grafo.AdicionarVertice(vertice1);
            grafo.AdicionarVertice(vertice2);
            grafo.AdicionarVertice(vertice3);

            var aresta12 = new Aresta(vertice1, vertice2, 13.7, 15.0, 60, "Rua", 1);
            var aresta23 = new Aresta(vertice2, vertice3, 8.2, 10.0, 50, "Avenida", 2);

            grafo.AdicionarAresta(aresta12);
            grafo.AdicionarAresta(aresta23);

            var arestas = grafo.ObterArestas();
            Assert.AreEqual(2, arestas.Count);
            CollectionAssert.Contains(arestas, aresta12);
            CollectionAssert.Contains(arestas, aresta23);
        }

        [TestMethod()]
        public void ObterVizinhosTest()
        {
            var grafo = new Grafo();
            var vertice1 = new Vertice(1, -19.8594055, -43.9189307);
            var vertice2 = new Vertice(2, -19.9227460, -43.9924033);
            var vertice3 = new Vertice(3, -19.9300000, -43.9800000);

            grafo.AdicionarVertice(vertice1);
            grafo.AdicionarVertice(vertice2);
            grafo.AdicionarVertice(vertice3);

            var aresta12 = new Aresta(vertice1, vertice2, 13.7, 15.0, 60, "Rua", 1);
            var aresta13 = new Aresta(vertice1, vertice3, 8.2, 10.0, 50, "Avenida", 2);

            grafo.AdicionarAresta(aresta12);
            grafo.AdicionarAresta(aresta13);

            var vizinhos1 = grafo.ObterVizinhos(1);
            Assert.AreEqual(2, vizinhos1.Count);
            CollectionAssert.Contains(vizinhos1, aresta12);
            CollectionAssert.Contains(vizinhos1, aresta13);

            Assert.AreEqual(0, grafo.ObterVizinhos(2).Count);
            Assert.AreEqual(0, grafo.ObterVizinhos(999).Count);
        }
    }
}
