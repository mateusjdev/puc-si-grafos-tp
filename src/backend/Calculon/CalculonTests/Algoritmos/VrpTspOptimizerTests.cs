using Microsoft.VisualStudio.TestTools.UnitTesting;
using Calculon.Core;
using Calculon.Algoritmos;

namespace Calculon.Algoritmos.Tests
{
    [TestClass()]
    public class VrpTspOptimizerTests
    {
        // Grafo em linha (arestas bidirecionais):
        //   1 --(d=10)-- 2 --(d=20)-- 3 --(d=30)-- 4        5 (isolado)
        //
        // Distancias de menor caminho a partir de 1: ate 2=10, 3=30, 4=60.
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

            Ligar(g, v1, v2, 10);
            Ligar(g, v2, v3, 20);
            Ligar(g, v3, v4, 30);

            return g;
        }

        // Cria as duas arestas (ida e volta) para simular aresta nao-direcionada.
        private static void Ligar(Grafo g, Vertice a, Vertice b, double dist)
        {
            g.AdicionarAresta(new Aresta(a, b, dist, dist, 60, "Rua", 1));
            g.AdicionarAresta(new Aresta(b, a, dist, dist, 60, "Rua", 1));
        }

        [TestMethod()]
        public void VisitaPoisNaOrdemDoVizinhoMaisProximo()
        {
            var motor = new MotorDeAlgoritmos();
            var pois = new List<long> { 2, 3, 4 };

            var r = motor.ResolverRota(CriarGrafo(), 1, pois, ETipoPeso.Distancia);

            // 1 -> 2 (10) -> 3 (20) -> 4 (30), sempre o mais proximo restante.
            CollectionAssert.AreEqual(new List<long> { 1, 2, 3, 4 }, r.Ordem.ToList());
            Assert.AreEqual(60.0, r.CustoTotal);
        }

        [TestMethod()]
        public void FechaCircuitoQuandoRetornarAOrigem()
        {
            var motor = new MotorDeAlgoritmos();
            var pois = new List<long> { 2, 3, 4 };

            var r = motor.ResolverRota(
                CriarGrafo(), 1, pois, ETipoPeso.Distancia, retornarAOrigem: true);

            // ...4, e volta de 4 ate 1 (= 60). Total 60 + 60 = 120.
            CollectionAssert.AreEqual(new List<long> { 1, 2, 3, 4, 1 }, r.Ordem.ToList());
            Assert.AreEqual(120.0, r.CustoTotal);
        }

        [TestMethod()]
        public void PoiInalcancavelDeixaCustoInfinito()
        {
            var motor = new MotorDeAlgoritmos();
            var pois = new List<long> { 2, 3, 5 };  // 5 e isolado

            var r = motor.ResolverRota(CriarGrafo(), 1, pois, ETipoPeso.Distancia);

            Assert.AreEqual(double.PositiveInfinity, r.CustoTotal);
            CollectionAssert.Contains(r.Ordem.ToList(), 5L);
        }

        [TestMethod()]
        public void SemPoisRotaContemApenasAOrigem()
        {
            var motor = new MotorDeAlgoritmos();
            var pois = new List<long>();

            var r = motor.ResolverRota(CriarGrafo(), 1, pois, ETipoPeso.Distancia);

            CollectionAssert.AreEqual(new List<long> { 1 }, r.Ordem.ToList());
            Assert.AreEqual(0.0, r.CustoTotal);
        }

        [TestMethod()]
        public void OrigemNaListaDePoisNaoEhVisitadaDuasVezes()
        {
            var motor = new MotorDeAlgoritmos();
            var pois = new List<long> { 1, 2, 3 };  // origem repetida na lista

            var r = motor.ResolverRota(CriarGrafo(), 1, pois, ETipoPeso.Distancia);

            // 1 aparece so no inicio; visita 2 e 3.
            CollectionAssert.AreEqual(new List<long> { 1, 2, 3 }, r.Ordem.ToList());
            Assert.AreEqual(30.0, r.CustoTotal);
        }
    }
}
