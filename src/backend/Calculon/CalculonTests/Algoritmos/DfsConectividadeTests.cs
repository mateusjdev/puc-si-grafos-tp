using Calculon.Algoritmos;
using Calculon.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Calculon.Algoritmos.Tests
{
    [TestClass()]
    public class DfsConectividadeTests
    {
        /// <summary>
        /// Cria um grafo dirigido de teste:
        ///   1 -> 2 -> 4
        ///   1 -> 3 -> 2
        ///   5 -> 6 (componente separado)
        /// </summary>
        private static Grafo CriarGrafo()
        {
            var g = new Grafo();
            var v1 = new Vertice(1, 0, 0);
            var v2 = new Vertice(2, 0, 0);
            var v3 = new Vertice(3, 0, 0);
            var v4 = new Vertice(4, 0, 0);
            var v5 = new Vertice(5, 0, 0);
            var v6 = new Vertice(6, 0, 0);

            g.AdicionarVertice(v1);
            g.AdicionarVertice(v2);
            g.AdicionarVertice(v3);
            g.AdicionarVertice(v4);
            g.AdicionarVertice(v5);
            g.AdicionarVertice(v6);

            g.AdicionarAresta(new Aresta(v1, v2, 10, 60, "Rua", 1));
            g.AdicionarAresta(new Aresta(v2, v4, 5, 60, "Rua", 1));
            g.AdicionarAresta(new Aresta(v1, v3, 3, 60, "Rua", 1));
            g.AdicionarAresta(new Aresta(v3, v2, 2, 60, "Rua", 1));
            g.AdicionarAresta(new Aresta(v5, v6, 4, 60, "Rua", 1));

            return g;
        }

        [TestMethod()]
        public void PontosConectadosEmCaminhoDirecionadoRetornaVerdadeiro()
        {
            var dfs = new DfsConectividade(destino: 4);

            var r = (ResultadoConectividade)dfs.Executar(CriarGrafo(), 1);

            Assert.IsTrue(r.Conectado);
            Assert.IsFalse(r.Bidirecional);
            Assert.AreEqual(1L, r.Origem);
            Assert.AreEqual(4L, r.Destino);
            Assert.AreEqual(1L, r.OrdemVisitacao[0]);
            Assert.AreEqual(4L, r.OrdemVisitacao[^1]);
        }

        [TestMethod()]
        public void ViaDeMaoUnicaBloqueiaSentidoInverso()
        {
            var dfs = new DfsConectividade(destino: 1);

            var r = (ResultadoConectividade)dfs.Executar(CriarGrafo(), 4);

            Assert.IsFalse(r.Conectado);
            CollectionAssert.AreEqual(new List<long> { 4 }, r.OrdemVisitacao.ToList());
        }

        [TestMethod()]
        public void ModoBidirecionalRetornaVerdadeiroQuandoHaIdaEVolta()
        {
            var g = CriarGrafo();
            var v4 = g.ObterVertice(4)!;
            var v1 = g.ObterVertice(1)!;
            g.AdicionarAresta(new Aresta(v4, v1, 8, 60, "Rua", 1));

            var dfs = new DfsConectividade(destino: 4, bidirecional: true);
            var r = (ResultadoConectividade)dfs.Executar(g, 1);

            Assert.IsTrue(r.Conectado);
            Assert.IsTrue(r.Bidirecional);
        }

        [TestMethod()]
        public void ModoBidirecionalRetornaFalsoQuandoFaltaRetorno()
        {
            var dfs = new DfsConectividade(destino: 4, bidirecional: true);

            var r = (ResultadoConectividade)dfs.Executar(CriarGrafo(), 1);

            Assert.IsFalse(r.Conectado);
            Assert.IsTrue(r.Bidirecional);
        }

        [TestMethod()]
        public void ComponentesDesconexosRetornamFalso()
        {
            var dfs = new DfsConectividade(destino: 6);

            var r = (ResultadoConectividade)dfs.Executar(CriarGrafo(), 1);

            Assert.IsFalse(r.Conectado);
            CollectionAssert.DoesNotContain(r.OrdemVisitacao.ToList(), 5L);
            CollectionAssert.DoesNotContain(r.OrdemVisitacao.ToList(), 6L);
        }

        [TestMethod()]
        public void GrafoComCicloNaoEntraEmLoopQuandoDestinoEhInalcancavel()
        {
            var g = CriarGrafo();
            var v4 = g.ObterVertice(4)!;
            var v1 = g.ObterVertice(1)!;
            g.AdicionarAresta(new Aresta(v4, v1, 7, 60, "Rua", 1));

            var dfs = new DfsConectividade(destino: 5);
            var r = (ResultadoConectividade)dfs.Executar(g, 1);

            Assert.IsFalse(r.Conectado);
            Assert.AreEqual(4, r.OrdemVisitacao.Count);
            CollectionAssert.AreEquivalent(
                new List<long> { 1, 2, 3, 4 },
                r.OrdemVisitacao.ToList());
        }

        [TestMethod()]
        public void OrigemIgualAoDestinoRetornaVerdadeiroComVisitaUnitaria()
        {
            var dfs = new DfsConectividade(destino: 1);

            var r = (ResultadoConectividade)dfs.Executar(CriarGrafo(), 1);

            Assert.IsTrue(r.Conectado);
            CollectionAssert.AreEqual(new List<long> { 1 }, r.OrdemVisitacao.ToList());
        }

        [TestMethod()]
        public void DestinoInexistenteRetornaFalsoSemLancarExcecao()
        {
            var dfs = new DfsConectividade(destino: 999);

            var r = (ResultadoConectividade)dfs.Executar(CriarGrafo(), 1);

            Assert.IsFalse(r.Conectado);
            Assert.AreEqual(0, r.OrdemVisitacao.Count);
        }

        [TestMethod()]
        public void OrigemInexistenteLancaArgumentException()
        {
            var dfs = new DfsConectividade(destino: 4);

            Assert.ThrowsException<ArgumentException>(
                () => dfs.Executar(CriarGrafo(), 999));
        }

        [TestMethod()]
        public void BuscaEmProfundidadeExploraRamoEParadaAntecipadaEncerraNoDestino()
        {
            // 1 -> 2 -> 4 e 1 -> 3:
            // Na DFS partindo de 1 até 4, visita 1 -> 2 -> 4 antes de explorar 3.
            var g = new Grafo();
            var v1 = new Vertice(1, 0, 0);
            var v2 = new Vertice(2, 0, 0);
            var v3 = new Vertice(3, 0, 0);
            var v4 = new Vertice(4, 0, 0);

            g.AdicionarVertice(v1);
            g.AdicionarVertice(v2);
            g.AdicionarVertice(v3);
            g.AdicionarVertice(v4);

            g.AdicionarAresta(new Aresta(v1, v2, 5, 60, "Rua", 1));
            g.AdicionarAresta(new Aresta(v1, v3, 5, 60, "Rua", 1));
            g.AdicionarAresta(new Aresta(v2, v4, 5, 60, "Rua", 1));

            var dfs = new DfsConectividade(destino: 4);
            var r = (ResultadoConectividade)dfs.Executar(g, 1);

            Assert.IsTrue(r.Conectado);
            CollectionAssert.AreEqual(new List<long> { 1, 2, 4 }, r.OrdemVisitacao.ToList());
        }
    }
}
