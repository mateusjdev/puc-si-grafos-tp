using Microsoft.VisualStudio.TestTools.UnitTesting;
using Calculon.Core;

namespace Calculon.Core.Tests
{
    [TestClass()]
    public class ListaDeAdjacenciaTests
    {
        [TestMethod()]
        public void ListaDeAdjacenciaTest()
        {
            var lista = new ListaDeAdjacencia();

            Assert.AreEqual(0, lista.ObterVizinhos(1).Count);
        }

        [TestMethod()]
        public void AdicionarVerticeTest()
        {
            var lista = new ListaDeAdjacencia();
            var v1 = new Vertice(1, -19.8594055, -43.9189307);
            var v2 = new Vertice(2, -19.9227460, -43.9924033);
            var aresta = new Aresta(v1, v2, 10.0, 12.0, 60.0, "Rua", 1);

            lista.AdicionarVertice(1);
            lista.AdicionarAresta(aresta);

            // Chamar novamente com o mesmo ID não deve sobrescrever as arestas existentes
            lista.AdicionarVertice(1);

            var vizinhos = lista.ObterVizinhos(1);
            Assert.AreEqual(1, vizinhos.Count);
            Assert.AreSame(aresta, vizinhos[0]);
        }

        [TestMethod()]
        public void AdicionarArestaTest()
        {
            var lista = new ListaDeAdjacencia();
            var v1 = new Vertice(1, -19.8594055, -43.9189307);
            var v2 = new Vertice(2, -19.9227460, -43.9924033);
            var v3 = new Vertice(3, -19.9300000, -43.9800000);

            var aresta12 = new Aresta(v1, v2, 10.0, 12.0, 60.0, "Rua", 1);
            var aresta13 = new Aresta(v1, v3, 15.0, 18.0, 50.0, "Avenida", 2);
            var arestaOrigemInexistente = new Aresta(v2, v3, 5.0, 6.0, 40.0, "Rua", 1);

            // Origem não cadastrada deve ser ignorada
            lista.AdicionarAresta(arestaOrigemInexistente);
            Assert.AreEqual(0, lista.ObterVizinhos(2).Count);

            // Origem cadastrada deve receber todas as arestas adicionadas
            lista.AdicionarVertice(1);
            lista.AdicionarAresta(aresta12);
            lista.AdicionarAresta(aresta13);

            var vizinhos = lista.ObterVizinhos(1);
            Assert.AreEqual(2, vizinhos.Count);
            CollectionAssert.Contains(vizinhos, aresta12);
            CollectionAssert.Contains(vizinhos, aresta13);
        }

        [TestMethod()]
        public void ObterVizinhosTest()
        {
            var lista = new ListaDeAdjacencia();
            var v1 = new Vertice(1, -19.8594055, -43.9189307);
            var v2 = new Vertice(2, -19.9227460, -43.9924033);
            var aresta = new Aresta(v1, v2, 10.0, 12.0, 60.0, "Rua", 1);

            // Vértice inexistente retorna lista vazia
            Assert.AreEqual(0, lista.ObterVizinhos(999).Count);

            lista.AdicionarVertice(1);
            lista.AdicionarAresta(aresta);

            var vizinhos = lista.ObterVizinhos(1);
            Assert.AreEqual(1, vizinhos.Count);

            // Deve retornar uma cópia da lista interna
            vizinhos.Clear();
            Assert.AreEqual(1, lista.ObterVizinhos(1).Count);
        }
    }
}
