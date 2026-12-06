using Microsoft.VisualStudio.TestTools.UnitTesting;
using Calculon.Core;

namespace Calculon.Core.Tests
{
    [TestClass()]
    public class ArestaTests
    {
        [TestMethod()]
        public void ArestaTest()
        {
            var origem = new Vertice(1, -19.8594055, -43.9189307);
            var destino = new Vertice(2, -19.9227460, -43.9924033);

            var aresta = new Aresta(origem, destino, 13.7, 15.5, 60.0, "Avenida", 2);

            Assert.AreSame(origem, aresta.Origem);
            Assert.AreSame(destino, aresta.Destino);
            Assert.AreEqual(13.7, aresta.Distancia);
            Assert.AreEqual(15.5, aresta.Tempo);
            Assert.AreEqual(60.0, aresta.VelocidadeMaxima);
            Assert.AreEqual("Avenida", aresta.TipoVia);
            Assert.AreEqual(2, aresta.QuantidadeFaixas);

            var arestaSemFaixas = new Aresta(origem, destino, 5.0, 6.0, 40.0, "Rua", null);
            Assert.IsNull(arestaSemFaixas.QuantidadeFaixas);
        }

        [TestMethod()]
        public void GetPesoTest()
        {
            var origem = new Vertice(1, -19.8594055, -43.9189307);
            var destino = new Vertice(2, -19.9227460, -43.9924033);
            var aresta = new Aresta(origem, destino, 13.7, 25.4, 60.0, "Rua", 1);

            Assert.AreEqual(13.7, aresta.GetPeso(ETipoPeso.Distancia));
            Assert.AreEqual(25.4, aresta.GetPeso(ETipoPeso.Tempo));
        }
    }
}
