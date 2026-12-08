using Calculon.Algoritmos;
using Calculon.Core;

namespace Calculon.Algoritmos.Tests
{
    [TestClass]
    public class BellmanFordSolverTests
    {
        private static Grafo CriarGrafo()
        {
            var grafo = new Grafo();
            for (int id = 1; id <= 5; id++)
            {
                grafo.AdicionarVertice(new Vertice(id, 0, 0));
            }

            grafo.AdicionarAresta(new Aresta(grafo.ObterVertice(1)!, grafo.ObterVertice(2)!, 4, 60, "Rua"));
            grafo.AdicionarAresta(new Aresta(grafo.ObterVertice(1)!, grafo.ObterVertice(3)!, 5, 60, "Rua"));
            grafo.AdicionarAresta(new Aresta(grafo.ObterVertice(2)!, grafo.ObterVertice(3)!, -2, 60, "Rua"));
            grafo.AdicionarAresta(new Aresta(grafo.ObterVertice(3)!, grafo.ObterVertice(4)!, 3, 60, "Rua"));
            return grafo;
        }

        [TestMethod]
        public void CalculaCaminhoMinimoComArestaNegativa()
        {
            var resultado = (ResultadoCaminhoMinimo)new BellmanFordSolver(ETipoPeso.Distancia)
                .Executar(CriarGrafo(), 1);

            Assert.IsFalse(resultado.CicloNegativo);
            Assert.AreEqual(0.0, resultado.DistanciaAte(1));
            Assert.AreEqual(2.0, resultado.DistanciaAte(3));
            Assert.AreEqual(5.0, resultado.DistanciaAte(4));
            Assert.AreEqual(double.PositiveInfinity, resultado.DistanciaAte(5));
            CollectionAssert.AreEqual(new List<long> { 1, 2, 3, 4 }, resultado.CaminhoAte(4));
            Assert.AreEqual(0, resultado.CaminhoAte(5).Count);
        }

        [TestMethod]
        public void DetectaCicloNegativoAlcancavel()
        {
            Grafo grafo = CriarGrafo();
            grafo.AdicionarAresta(new Aresta(grafo.ObterVertice(3)!, grafo.ObterVertice(2)!, 1, 60, "Rua"));

            var resultado = (ResultadoCaminhoMinimo)new BellmanFordSolver(ETipoPeso.Distancia)
                .Executar(grafo, 1);

            Assert.IsTrue(resultado.CicloNegativo);
            Assert.AreEqual(0, resultado.CaminhoAte(4).Count);
        }

        [TestMethod]
        public void IgnoraCicloNegativoInalcancavel()
        {
            Grafo grafo = CriarGrafo();
            var vertice6 = new Vertice(6, 0, 0);
            var vertice7 = new Vertice(7, 0, 0);
            grafo.AdicionarVertice(vertice6);
            grafo.AdicionarVertice(vertice7);
            grafo.AdicionarAresta(new Aresta(vertice6, vertice7, -2, 60, "Rua"));
            grafo.AdicionarAresta(new Aresta(vertice7, vertice6, 1, 60, "Rua"));

            var resultado = (ResultadoCaminhoMinimo)new BellmanFordSolver(ETipoPeso.Distancia)
                .Executar(grafo, 1);

            Assert.IsFalse(resultado.CicloNegativo);
        }

        [TestMethod]
        public void OrigemInexistenteLancaExcecao()
        {
            var solver = new BellmanFordSolver(ETipoPeso.Distancia);

            Assert.ThrowsException<ArgumentException>(() => solver.Executar(CriarGrafo(), 999));
        }

        [TestMethod]
        public void MetricasProfiler_RegistraPassagensEArestasDoBellmanFord()
        {
            var profiler = new MetricasProfiler();
            var solver = new BellmanFordSolver(ETipoPeso.Distancia, profiler);

            solver.Executar(CriarGrafo(), 1);

            MetricasProfiler.MetricasSnapshot metricas = profiler.ObterMetricas();
            Assert.AreEqual(9L, metricas.VerticesVisitados);
            Assert.AreEqual(12L, metricas.ArestasExploradas);
            Assert.AreEqual(4L, metricas.RelaxamentosBemSucedidos);
            Assert.IsTrue(metricas.TempoExecucaoMs >= 0);
            Assert.IsTrue(metricas.MemoriaEstimadaKB > 0);
        }
    }
}
