using Calculon.Parsing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Calculon.Parsing.Tests
{
    [TestClass]
    public class ConversorAtributosTests
    {
        private readonly ConversorAtributos _conversor = new();

        [TestMethod]
        [DataRow("motorway", true)]
        [DataRow("motorway_link", true)]
        [DataRow("trunk", true)]
        [DataRow("primary", true)]
        [DataRow("secondary", true)]
        [DataRow("tertiary", true)]
        [DataRow("residential", true)]
        [DataRow("unclassified", true)]
        [DataRow("living_street", true)]
        [DataRow("service", true)]
        [DataRow("PRIMARY", true)]
        [DataRow("footway", false)]
        [DataRow("pedestrian", false)]
        [DataRow("steps", false)]
        [DataRow("cycleway", false)]
        [DataRow("path", false)]
        [DataRow("construction", false)]
        public void ViaTrafegavel_ClassificaViasCorretamente(string highway, bool esperado)
        {
            var props = new Dictionary<string, object?> { ["highway"] = highway };

            Assert.AreEqual(esperado, _conversor.ViaTrafegavel(props));
        }

        [TestMethod]
        public void ViaTrafegavel_SemHighway_RetornaFalso()
        {
            Assert.IsFalse(_conversor.ViaTrafegavel(null));
            Assert.IsFalse(_conversor.ViaTrafegavel(new Dictionary<string, object?> { ["name"] = "Sem tipo" }));
        }

        [TestMethod]
        [DataRow("yes", "residential", null, SentidoVia.MaoUnicaDireta)]
        [DataRow("1", "residential", null, SentidoVia.MaoUnicaDireta)]
        [DataRow("true", "residential", null, SentidoVia.MaoUnicaDireta)]
        [DataRow("-1", "residential", null, SentidoVia.MaoUnicaReversa)]
        [DataRow("reverse", "residential", null, SentidoVia.MaoUnicaReversa)]
        [DataRow("no", "motorway", null, SentidoVia.MaoDupla)]
        [DataRow("0", "primary", null, SentidoVia.MaoDupla)]
        [DataRow("false", "primary", null, SentidoVia.MaoDupla)]
        [DataRow(null, "residential", null, SentidoVia.MaoDupla)]
        [DataRow(null, "motorway", null, SentidoVia.MaoUnicaDireta)]
        [DataRow(null, "motorway_link", null, SentidoVia.MaoUnicaDireta)]
        [DataRow(null, "secondary", "roundabout", SentidoVia.MaoUnicaDireta)]
        public void ResolverSentido_InterpretaOnewayERegrasImplicitas(
            string? oneway,
            string highway,
            string? junction,
            SentidoVia esperado)
        {
            var props = new Dictionary<string, object?> { ["highway"] = highway };
            if (oneway is not null) props["oneway"] = oneway;
            if (junction is not null) props["junction"] = junction;

            SentidoVia resultado = _conversor.ResolverSentido(props, highway);

            Assert.AreEqual(esperado, resultado);
        }

        [TestMethod]
        [DataRow("60", "residential", 60.0)]
        [DataRow("60 km/h", "residential", 60.0)]
        [DataRow("80km/h", "primary", 80.0)]
        [DataRow("50 kph", "secondary", 50.0)]
        [DataRow("40,5", "secondary", 40.5)]
        [DataRow("30 mph", "secondary", 30.0 * 1.60934)]
        [DataRow(null, "motorway", 80.0)]
        [DataRow(null, "trunk", 70.0)]
        [DataRow(null, "primary", 60.0)]
        [DataRow(null, "secondary", 50.0)]
        [DataRow(null, "tertiary", 40.0)]
        [DataRow(null, "primary_link", 40.0)]
        [DataRow(null, "residential", 30.0)]
        [DataRow(null, "unclassified", 30.0)]
        [DataRow(null, "living_street", 20.0)]
        [DataRow(null, "service", 20.0)]
        [DataRow("BR:urban", "primary", 60.0)]
        [DataRow("signals", "secondary", 50.0)]
        [DataRow("-50", "residential", 30.0)]
        [DataRow("0", "tertiary", 40.0)]
        public void ResolverVelocidadeMaxima_NormalizaEAplicaFallback(
            string? maxspeed,
            string highway,
            double esperadoKmh)
        {
            var props = new Dictionary<string, object?> { ["highway"] = highway };
            if (maxspeed is not null) props["maxspeed"] = maxspeed;

            double velocidade = _conversor.ResolverVelocidadeMaxima(props, highway);

            Assert.AreEqual(esperadoKmh, velocidade, 1e-6);
        }

        [TestMethod]
        public void ResolverQuantidadeFaixas_InterpretaInteiroPositivoOuRetornaNull()
        {
            Assert.AreEqual(3, _conversor.ResolverQuantidadeFaixas(new Dictionary<string, object?> { ["lanes"] = "3" }));
            Assert.AreEqual(2, _conversor.ResolverQuantidadeFaixas(new Dictionary<string, object?> { ["lanes"] = 2 }));
            Assert.IsNull(_conversor.ResolverQuantidadeFaixas(new Dictionary<string, object?>()));
            Assert.IsNull(_conversor.ResolverQuantidadeFaixas(new Dictionary<string, object?> { ["lanes"] = "0" }));
            Assert.IsNull(_conversor.ResolverQuantidadeFaixas(new Dictionary<string, object?> { ["lanes"] = "-2" }));
            Assert.IsNull(_conversor.ResolverQuantidadeFaixas(new Dictionary<string, object?> { ["lanes"] = "duas" }));
        }

        [TestMethod]
        public void Converter_ModoEstritoComTagsInvalidas_LancaAtributoViarioInvalidoException()
        {
            var propsMaxspeed = new Dictionary<string, object?> { ["highway"] = "primary", ["maxspeed"] = "BR:urban" };
            var exSpeed = Assert.ThrowsException<AtributoViarioInvalidoException>(() =>
                _conversor.Converter(propsMaxspeed, "way/1", modoEstrito: true));
            Assert.AreEqual("maxspeed", exSpeed.NomeAtributo);
            Assert.AreEqual("way/1", exSpeed.FeatureId);

            var propsOneway = new Dictionary<string, object?> { ["highway"] = "primary", ["oneway"] = "invalido" };
            var exOneway = Assert.ThrowsException<AtributoViarioInvalidoException>(() =>
                _conversor.Converter(propsOneway, "way/2", modoEstrito: true));
            Assert.AreEqual("oneway", exOneway.NomeAtributo);

            var propsLanes = new Dictionary<string, object?> { ["highway"] = "primary", ["lanes"] = "-3" };
            var exLanes = Assert.ThrowsException<AtributoViarioInvalidoException>(() =>
                _conversor.Converter(propsLanes, "way/3", modoEstrito: true));
            Assert.AreEqual("lanes", exLanes.NomeAtributo);
        }

        [TestMethod]
        public void Converter_SemHighway_LancaAtributoViarioInvalidoException()
        {
            var ex = Assert.ThrowsException<AtributoViarioInvalidoException>(() =>
                _conversor.Converter(new Dictionary<string, object?>(), "way/99"));

            Assert.AreEqual("highway", ex.NomeAtributo);
            Assert.AreEqual("way/99", ex.FeatureId);
        }
    }
}

