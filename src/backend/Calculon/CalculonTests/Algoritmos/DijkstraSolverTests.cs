using Calculon.Algoritmos;
using Calculon.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;

namespace Calculon.Algoritmos.Tests
{
    [TestClass()]
    public class DijkstraSolverTests
    {
        /// <summary>
        /// Monta um grafo de teste com pesos de distância e tempo escolhidos
        /// para que o caminho ótimo por distância e por tempo sejam diferentes.
        ///
        ///   1 --(d=10, t=1)--> 2 --(d=1, t=1)--> 4
        ///   1 --(d=3,  t=10)-> 3 --(d=2, t=10)-> 2
        ///   5 fica isolado (inalcançável a partir de 1).
        ///
        /// Por DISTÂNCIA, o menor caminho de 1 a 4 é 1->3->2->4 (custo 6).
        /// Por TEMPO,    o menor caminho de 1 a 4 é 1->2->4     (custo 2).
        /// </summary>
        private static Grafo CriarGrafo()
        {
            var g = new Grafo();
            var v1 = new Vertice(1, 0, 0);
            var v2 = new Vertice(2, 0, 0);
            var v3 = new Vertice(3, 0, 0);
            var v4 = new Vertice(4, 0, 0);
            var v5 = new Vertice(5, 0, 0);

            g.AdicionarVertice(v1);
            g.AdicionarVertice(v2);
            g.AdicionarVertice(v3);
            g.AdicionarVertice(v4);
            g.AdicionarVertice(v5);

            g.AdicionarAresta(new Aresta(v1, v2, 10, 60, "Rua", 1));
            g.AdicionarAresta(new Aresta(v1, v3, 3, 60, "Rua", 1));
            g.AdicionarAresta(new Aresta(v3, v2, 2, 60, "Rua", 1));
            g.AdicionarAresta(new Aresta(v2, v4, 1, 60, "Rua", 1));

            return g;
        }

        [TestMethod()]
        public void CaminhoMinimoPorDistancia()
        {
            var solver = new DijkstraSolver(ETipoPeso.Distancia);

            var r = (ResultadoCaminhoMinimo)solver.Executar(CriarGrafo(), 1);

            Assert.AreEqual(0.0, r.DistanciaAte(1));
            Assert.AreEqual(5.0, r.DistanciaAte(2));  // 1->3->2
            Assert.AreEqual(3.0, r.DistanciaAte(3));  // 1->3
            Assert.AreEqual(6.0, r.DistanciaAte(4));  // 1->3->2->4
            CollectionAssert.AreEqual(new List<long> { 1, 3, 2, 4 }, r.CaminhoAte(4));
        }

        [TestMethod()]
        public void CaminhoMinimoPorTempo()
        {
            var solver = new DijkstraSolver(ETipoPeso.Tempo);

            var r = (ResultadoCaminhoMinimo)solver.Executar(CriarGrafo(), 1);

            Assert.AreEqual(0.1, r.DistanciaAte(4));  // 1->3->2->4
            CollectionAssert.AreEqual(new List<long> { 1, 3, 2, 4 }, r.CaminhoAte(4));
        }

        [TestMethod()]
        public void OrigemTemDistanciaZeroECaminhoUnitario()
        {
            var solver = new DijkstraSolver(ETipoPeso.Distancia);

            var r = (ResultadoCaminhoMinimo)solver.Executar(CriarGrafo(), 1);

            Assert.AreEqual(0.0, r.DistanciaAte(1));
            CollectionAssert.AreEqual(new List<long> { 1 }, r.CaminhoAte(1));
        }

        [TestMethod()]
        public void VerticeInalcancavelFicaComInfinitoECaminhoVazio()
        {
            var solver = new DijkstraSolver(ETipoPeso.Distancia);

            var r = (ResultadoCaminhoMinimo)solver.Executar(CriarGrafo(), 1);

            Assert.AreEqual(double.PositiveInfinity, r.DistanciaAte(5));
            Assert.IsFalse(r.Dist.ContainsKey(5));
            Assert.AreEqual(0, r.CaminhoAte(5).Count);
        }

        [TestMethod()]
        public void ParadaAntecipadaRetornaCaminhoCorretoAteODestino()
        {
            var solver = new DijkstraSolver(ETipoPeso.Distancia, destino: 4);

            var r = (ResultadoCaminhoMinimo)solver.Executar(CriarGrafo(), 1);

            Assert.AreEqual(6.0, r.DistanciaAte(4));
            CollectionAssert.AreEqual(new List<long> { 1, 3, 2, 4 }, r.CaminhoAte(4));
        }

        [TestMethod()]
        public void PredNaoContemAOrigem()
        {
            var solver = new DijkstraSolver(ETipoPeso.Distancia);

            var r = (ResultadoCaminhoMinimo)solver.Executar(CriarGrafo(), 1);

            Assert.IsFalse(r.Pred.ContainsKey(1));
            Assert.AreEqual(3L, r.Pred[2]);  // 2 foi descoberto a partir de 3
        }

        [TestMethod()]
        public void OrigemInexistenteLancaExcecao()
        {
            var solver = new DijkstraSolver(ETipoPeso.Distancia);

            Assert.ThrowsException<ArgumentException>(
                () => solver.Executar(CriarGrafo(), 999));
        }

        [TestMethod()]
        public void PesoNegativoLancaExcecao()
        {
            var g = new Grafo();
            var v1 = new Vertice(1, 0, 0);
            var v2 = new Vertice(2, 0, 0);
            g.AdicionarVertice(v1);
            g.AdicionarVertice(v2);
            g.AdicionarAresta(new Aresta(v1, v2, -5, 1, 60, "Rua", 1));

            var solver = new DijkstraSolver(ETipoPeso.Distancia);

            Assert.ThrowsException<InvalidOperationException>(
                () => solver.Executar(g, 1));
        }

        [TestMethod]
        public void MetricasProfiler_RegistraVisitasArestasERelaxamentosDoDijkstra()
        {
            var profiler = new MetricasProfiler();
            var solver = new DijkstraSolver(ETipoPeso.Distancia, metricasProfiler: profiler);

            solver.Executar(CriarGrafo(), 1);

            MetricasProfiler.MetricasSnapshot metricas = profiler.ObterMetricas();
            Assert.AreEqual(4L, metricas.VerticesVisitados);
            Assert.AreEqual(13L, metricas.ArestasExploradas);
            Assert.AreEqual(5L, metricas.RelaxamentosBemSucedidos);
            Assert.IsTrue(metricas.TempoExecucaoMs >= 0);
            Assert.IsTrue(metricas.MemoriaEstimadaKB > 0);
        }
    }
}
