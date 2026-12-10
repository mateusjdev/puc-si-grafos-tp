using Calculon.Core;
using Calculon.Geoprocessamento;
using Calculon.Parsing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Calculon.Parsing.Tests
{
    [TestClass]
    public class ConversorGeometriaTests
    {
        private readonly ConversorGeometria _conversor = new();

        [TestMethod]
        public void ValidarLineString_Valido_NaoLancaExcecao()
        {
            var geometria = new GeoJsonGeometry
            {
                Type = "LineString",
                Coordinates =
                [
                    [-43.93780, -19.92080],
                    [-43.93695, -19.92145, 850.5]
                ]
            };

            _conversor.ValidarLineString(geometria, "way/1");
        }

        [TestMethod]
        public void ValidarLineString_GeometriaNulaOuTipoInvalido_LancaGeometriaInvalidaException()
        {
            Assert.ThrowsException<GeometriaInvalidaException>(() =>
                _conversor.ValidarLineString(null, "way/1"));

            var ponto = new GeoJsonGeometry { Type = "Point", Coordinates = null };
            var ex = Assert.ThrowsException<GeometriaInvalidaException>(() =>
                _conversor.ValidarLineString(ponto, "node/1"));

            Assert.AreEqual("Point", ex.TipoGeometria);
            Assert.AreEqual("node/1", ex.FeatureId);
        }

        [TestMethod]
        public void ValidarLineString_MenosDeDoisPontosOuForaDoIntervalo_LancaGeometriaInvalidaException()
        {
            var umPonto = new GeoJsonGeometry
            {
                Type = "LineString",
                Coordinates = [[-43.93780, -19.92080]]
            };
            Assert.ThrowsException<GeometriaInvalidaException>(() => _conversor.ValidarLineString(umPonto));

            var latInvalida = new GeoJsonGeometry
            {
                Type = "LineString",
                Coordinates = [[-43.93780, -95.0], [-43.93695, -19.92145]]
            };
            Assert.ThrowsException<GeometriaInvalidaException>(() => _conversor.ValidarLineString(latInvalida));

            var lonInvalida = new GeoJsonGeometry
            {
                Type = "LineString",
                Coordinates = [[185.0, -19.92080], [-43.93695, -19.92145]]
            };
            Assert.ThrowsException<GeometriaInvalidaException>(() => _conversor.ValidarLineString(lonInvalida));
        }

        [TestMethod]
        public void CalcularDistanciaETempo_CorrespondemAsFormulasDocumentadas()
        {
            var a = new Vertice(1, -19.92080, -43.93780);
            var b = new Vertice(2, -19.92145, -43.93695);

            double distancia = _conversor.CalcularDistanciaHaversine(a, b);
            double esperadoHaversine = CalculoGeodesico.CalcularDistanciaHaversineMetros(
                a.Latitude, a.Longitude, b.Latitude, b.Longitude);

            Assert.AreEqual(esperadoHaversine, distancia, 1e-9);
            Assert.IsTrue(distancia > 100.0 && distancia < 130.0);

            double tempo = _conversor.CalcularTempoSegundos(distancia, 60.0);
            Assert.AreEqual(3.6 * distancia / 60.0, tempo, 1e-9);
        }

        [TestMethod]
        public void ConverterSegmentos_RespeitaSentidosECalculaTempoEmSegundosNaAresta()
        {
            var v1 = new Vertice(1, -19.92080, -43.93780);
            var v2 = new Vertice(2, -19.92145, -43.93695);
            double distanciaEsperada = _conversor.CalcularDistanciaHaversine(v1, v2);
            double tempoEsperado = _conversor.CalcularTempoSegundos(distanciaEsperada, 60.0);

            var direta = new AtributosVia("primary", SentidoVia.MaoUnicaDireta, 60.0, 3);
            List<Aresta> arestasDiretas = _conversor.ConverterSegmentos([v1, v2], direta);
            Assert.AreEqual(1, arestasDiretas.Count);
            Assert.AreEqual(1, arestasDiretas[0].Origem.Id);
            Assert.AreEqual(2, arestasDiretas[0].Destino.Id);
            Assert.AreEqual(distanciaEsperada, arestasDiretas[0].GetPeso(ETipoPeso.Distancia), 1e-6);
            Assert.AreEqual(tempoEsperado, arestasDiretas[0].GetPeso(ETipoPeso.Tempo), 1e-6);
            Assert.AreEqual("primary", arestasDiretas[0].TipoVia);
            Assert.AreEqual(3, arestasDiretas[0].QuantidadeFaixas);

            var reversa = new AtributosVia("secondary", SentidoVia.MaoUnicaReversa, 50.0, null);
            List<Aresta> arestasReversas = _conversor.ConverterSegmentos([v1, v2], reversa);
            Assert.AreEqual(1, arestasReversas.Count);
            Assert.AreEqual(2, arestasReversas[0].Origem.Id);
            Assert.AreEqual(1, arestasReversas[0].Destino.Id);
            Assert.AreEqual(-1, arestasReversas[0].QuantidadeFaixas);

            var dupla = new AtributosVia("residential", SentidoVia.MaoDupla, 30.0, 2);
            List<Aresta> arestasDuplas = _conversor.ConverterSegmentos([v1, v2], dupla);
            Assert.AreEqual(2, arestasDuplas.Count);
            Assert.IsTrue(arestasDuplas.Any(a => a.Origem.Id == 1 && a.Destino.Id == 2));
            Assert.IsTrue(arestasDuplas.Any(a => a.Origem.Id == 2 && a.Destino.Id == 1));
        }

        [TestMethod]
        public void ConverterSegmentos_IgnoraAutoLacosDeVerticesConsecutivosIguais()
        {
            var v1 = new Vertice(1, -19.92080, -43.93780);
            var v2 = new Vertice(2, -19.92145, -43.93695);
            var atributos = new AtributosVia("residential", SentidoVia.MaoUnicaDireta, 30.0, null);

            List<Aresta> arestas = _conversor.ConverterSegmentos([v1, v1, v2], atributos);

            Assert.AreEqual(1, arestas.Count);
            Assert.AreEqual(1, arestas[0].Origem.Id);
            Assert.AreEqual(2, arestas[0].Destino.Id);
        }
    }
}

