using Calculon.Parsing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Calculon.Parsing.Tests
{
    [TestClass]
    public class IdentificadorVerticeCoordenadaTests
    {
        [TestMethod]
        public void GerarId_CoordenadasQueArredondamParaMesmoPonto_RetornamMesmoIdPositivo()
        {
            long id1 = IdentificadorVerticeCoordenada.GerarId(-19.9208001, -43.9378004);
            long id2 = IdentificadorVerticeCoordenada.GerarId(-19.9207998, -43.9377997);

            Assert.IsTrue(id1 > 0);
            Assert.AreEqual(id1, id2);
        }

        [TestMethod]
        public void GerarId_CoordenadasProximasMasDistintasEm6Casas_RetornamIdsDistintos()
        {
            long idBase = IdentificadorVerticeCoordenada.GerarId(-19.920800, -43.937800);
            long idLatVizinha = IdentificadorVerticeCoordenada.GerarId(-19.920801, -43.937800);
            long idLonVizinha = IdentificadorVerticeCoordenada.GerarId(-19.920800, -43.937801);

            Assert.AreNotEqual(idBase, idLatVizinha);
            Assert.AreNotEqual(idBase, idLonVizinha);
            Assert.AreNotEqual(idLatVizinha, idLonVizinha);
        }

        [TestMethod]
        public void GerarId_CoordenadasDeFronteira_SaoPositivasEUnicas()
        {
            (double Lat, double Lon)[] fronteiras =
            {
                (-90.0, -180.0),
                (-90.0, 0.0),
                (-90.0, 180.0),
                (0.0, -180.0),
                (0.0, 0.0),
                (-0.0, -0.0),
                (0.0, 180.0),
                (90.0, -180.0),
                (90.0, 0.0),
                (90.0, 180.0)
            };

            var ids = new HashSet<long>();
            foreach ((double lat, double lon) in fronteiras)
            {
                long id = IdentificadorVerticeCoordenada.GerarId(lat, lon);
                Assert.IsTrue(id > 0, $"ID deveria ser positivo para ({lat}, {lon}), obtido {id}.");
                ids.Add(id);
            }

            // (-0.0, -0.0) e (0.0, 0.0) produzem o mesmo ID; os outros 9 pontos são distintos.
            Assert.AreEqual(9, ids.Count);
        }

        [TestMethod]
        public void GerarId_CoordenadasForaDoIntervaloOuNaoFinitas_LancaArgumentOutOfRangeException()
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                IdentificadorVerticeCoordenada.GerarId(-90.0001, 0.0));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                IdentificadorVerticeCoordenada.GerarId(90.0001, 0.0));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                IdentificadorVerticeCoordenada.GerarId(0.0, -180.0001));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                IdentificadorVerticeCoordenada.GerarId(0.0, 180.0001));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                IdentificadorVerticeCoordenada.GerarId(double.NaN, 0.0));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                IdentificadorVerticeCoordenada.GerarId(0.0, double.PositiveInfinity));
        }
    }
}
