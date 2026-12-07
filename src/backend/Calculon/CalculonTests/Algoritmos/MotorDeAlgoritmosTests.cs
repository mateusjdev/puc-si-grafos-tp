using Microsoft.VisualStudio.TestTools.UnitTesting;
using Calculon.Core;
using Calculon.Algoritmos;

namespace Calculon.Algoritmos.Tests
{
    [TestClass()]
    public class MotorDeAlgoritmosTests
    {
        //   1 --(d=10, t=1)--> 2 --(d=1, t=1)--> 4
        //   1 --(d=3,  t=10)-> 3 --(d=2, t=10)-> 2
        private static Grafo CriarGrafo()
        {
            var g = new Grafo();
            var v1 = new Vertice(1, 0, 0);
            var v2 = new Vertice(2, 0, 0);
            var v3 = new Vertice(3, 0, 0);
            var v4 = new Vertice(4, 0, 0);

            g.AdicionarVertice(v1);
            g.AdicionarVertice(v2);
            g.AdicionarVertice(v3);
            g.AdicionarVertice(v4);

            g.AdicionarAresta(new Aresta(v1, v2, 10, 60, "Rua", 1));
            g.AdicionarAresta(new Aresta(v1, v3, 3, 60, "Rua", 1));
            g.AdicionarAresta(new Aresta(v3, v2, 2, 60, "Rua", 1));
            g.AdicionarAresta(new Aresta(v2, v4, 1, 60, "Rua", 1));

            return g;
        }

        [TestMethod()]
        public void CalcularCaminhoPorDistancia()
        {
            var motor = new MotorDeAlgoritmos();

            var r = motor.CalcularCaminho(CriarGrafo(), 1, 4, ETipoPeso.Distancia);

            Assert.AreEqual(6.0, r.DistanciaAte(4));
            CollectionAssert.AreEqual(new List<long> { 1, 3, 2, 4 }, r.CaminhoAte(4));
        }

        [TestMethod()]
        public void CalcularCaminhoPorTempo()
        {
            var motor = new MotorDeAlgoritmos();

            var r = motor.CalcularCaminho(CriarGrafo(), 1, 4, ETipoPeso.Tempo);

            Assert.AreEqual(0.1, r.DistanciaAte(4));  // 1->3->2->4
            CollectionAssert.AreEqual(new List<long> { 1, 3, 2, 4 }, r.CaminhoAte(4));
        }

        [TestMethod()]
        public void MatrizDistanciasEntrePois()
        {
            var motor = new MotorDeAlgoritmos();
            var pois = new List<long> { 1, 2, 4 };

            double[][] m = motor.MatrizDistancias(CriarGrafo(), pois, ETipoPeso.Distancia);

            // Diagonal zerada.
            Assert.AreEqual(0.0, m[0][0]);
            Assert.AreEqual(0.0, m[1][1]);
            Assert.AreEqual(0.0, m[2][2]);

            // 1->2 = 5 (via 3), 1->4 = 6, 2->4 = 1.
            Assert.AreEqual(5.0, m[0][1]);
            Assert.AreEqual(6.0, m[0][2]);
            Assert.AreEqual(1.0, m[1][2]);
        }

        [TestMethod()]
        public void MatrizDistanciasMarcaParInalcancavelComoInfinito()
        {
            var motor = new MotorDeAlgoritmos();
            var pois = new List<long> { 4, 1 };  // de 4 nao se alcanca 1

            double[][] m = motor.MatrizDistancias(CriarGrafo(), pois, ETipoPeso.Distancia);

            Assert.AreEqual(double.PositiveInfinity, m[0][1]);  // 4 -> 1 inalcancavel
            Assert.AreEqual(6.0, m[1][0]);                      // 1 -> 4 = 6
        }

        [TestMethod()]
        public void VerificarConectividadeDirecionadaEBidirecional()
        {
            var motor = new MotorDeAlgoritmos();
            var g = CriarGrafo();

            var ida = motor.VerificarConectividade(g, 1, 4);
            var volta = motor.VerificarConectividade(g, 4, 1);
            var bidirecionalSemVolta = motor.VerificarConectividade(g, 1, 4, bidirecional: true);

            Assert.IsTrue(ida.Conectado);
            Assert.IsFalse(volta.Conectado);
            Assert.IsFalse(bidirecionalSemVolta.Conectado);

            g.AdicionarAresta(new Aresta(g.ObterVertice(4)!, g.ObterVertice(1)!, 4, 60, "Rua", 1));
            var bidirecionalComVolta = motor.VerificarConectividade(g, 1, 4, bidirecional: true);

            Assert.IsTrue(bidirecionalComVolta.Conectado);
        }

        [TestMethod()]
        public void CalcularCaminhoParaDestinoInalcancavelRetornaInfinitoECaminhoVazio()
        {
            var motor = new MotorDeAlgoritmos();

            var r = motor.CalcularCaminho(CriarGrafo(), 4, 1, ETipoPeso.Distancia);

            Assert.AreEqual(double.PositiveInfinity, r.DistanciaAte(1));
            Assert.AreEqual(0, r.CaminhoAte(1).Count);
        }

        [TestMethod()]
        public void ResolverRotaComRetornarAOrigemFalhaQuandoPoiNaoTemVolta()
        {
            var motor = new MotorDeAlgoritmos();
            var pois = new List<long> { 2, 4 };

            var r = motor.ResolverRota(
                CriarGrafo(), 1, pois, ETipoPeso.Distancia, retornarAOrigem: true);

            Assert.AreEqual(double.PositiveInfinity, r.CustoTotal);
            CollectionAssert.Contains(r.Ordem.ToList(), 2L);
            CollectionAssert.Contains(r.Ordem.ToList(), 4L);
        }
    }
}
