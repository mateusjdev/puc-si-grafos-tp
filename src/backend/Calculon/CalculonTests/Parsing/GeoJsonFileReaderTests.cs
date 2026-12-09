using System.Text;
using Calculon.Parsing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Calculon.Parsing.Tests
{
    [TestClass]
    public class GeoJsonFileReaderTests
    {
        [TestMethod]
        public void LerArquivo_ArquivoValido_DesserializaFeatureCollection()
        {
            string caminhoTemp = Path.Combine(Path.GetTempPath(), $"calculon_test_{Guid.NewGuid():N}.geojson");
            string json = """
            {
              "type": "FeatureCollection",
              "features": [
                {
                  "type": "Feature",
                  "id": "way/4821901",
                  "geometry": {
                    "type": "LineString",
                    "coordinates": [[-43.93780, -19.92080], [-43.93695, -19.92145]]
                  },
                  "properties": {
                    "highway": "primary",
                    "oneway": "yes",
                    "maxspeed": "60",
                    "lanes": "3"
                  }
                }
              ]
            }
            """;

            try
            {
                File.WriteAllText(caminhoTemp, json, Encoding.UTF8);
                var reader = new GeoJsonFileReader();

                GeoJsonFeatureCollection colecao = reader.LerArquivo(caminhoTemp);

                Assert.AreEqual("FeatureCollection", colecao.Type);
                Assert.IsNotNull(colecao.Features);
                Assert.AreEqual(1, colecao.Features.Count);
                Assert.AreEqual("way/4821901", colecao.Features[0].Id);
                Assert.AreEqual("LineString", colecao.Features[0].Geometry?.Type);
                Assert.AreEqual(2, colecao.Features[0].Geometry?.Coordinates?.Length);
            }
            finally
            {
                if (File.Exists(caminhoTemp))
                {
                    File.Delete(caminhoTemp);
                }
            }
        }

        [TestMethod]
        public void LerArquivo_ArquivoInexistente_LancaArquivoGeoJsonNaoEncontradoException()
        {
            var reader = new GeoJsonFileReader();
            string caminhoInexistente = Path.Combine(Path.GetTempPath(), $"nao_existe_{Guid.NewGuid():N}.geojson");

            var ex = Assert.ThrowsException<ArquivoGeoJsonNaoEncontradoException>(() =>
                reader.LerArquivo(caminhoInexistente));

            Assert.AreEqual(caminhoInexistente, ex.CaminhoArquivo);
        }

        [TestMethod]
        public void LerStream_JsonCorrompido_LancaFormatoGeoJsonInvalidoException()
        {
            var reader = new GeoJsonFileReader();
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes("{ \"type\": \"FeatureCollection\", "));

            Assert.ThrowsException<FormatoGeoJsonInvalidoException>(() => reader.LerStream(stream));
        }

        [TestMethod]
        public void LerStream_TipoRaizDiferenteDeFeatureCollection_LancaFormatoGeoJsonInvalidoException()
        {
            var reader = new GeoJsonFileReader();
            string json = """{ "type": "Feature", "geometry": null, "properties": {} }""";
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));

            Assert.ThrowsException<FormatoGeoJsonInvalidoException>(() => reader.LerStream(stream));
        }

        [TestMethod]
        public void LerStream_SemPropriedadeFeatures_LancaFormatoGeoJsonInvalidoException()
        {
            var reader = new GeoJsonFileReader();
            string json = """{ "type": "FeatureCollection" }""";
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));

            Assert.ThrowsException<FormatoGeoJsonInvalidoException>(() => reader.LerStream(stream));
        }

        [TestMethod]
        public void LerStream_IdNumericoEGeometriasMistas_DesserializaSemFalharColecao()
        {
            var reader = new GeoJsonFileReader();
            string json = """
            {
              "type": "FeatureCollection",
              "features": [
                {
                  "type": "Feature",
                  "id": 998877,
                  "geometry": {
                    "type": "Point",
                    "coordinates": [-43.93780, -19.92080]
                  },
                  "properties": { "name": "Praça Sete" }
                },
                {
                  "type": "Feature",
                  "id": "way/100",
                  "geometry": {
                    "type": "LineString",
                    "coordinates": [[-43.93780, -19.92080, 850.0], [-43.93695, -19.92145, 852.0]]
                  },
                  "properties": { "highway": "residential" }
                }
              ]
            }
            """;

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
            GeoJsonFeatureCollection colecao = reader.LerStream(stream);

            Assert.AreEqual(2, colecao.Features!.Count);
            Assert.AreEqual("998877", colecao.Features[0].Id);
            Assert.AreEqual("Point", colecao.Features[0].Geometry?.Type);
            Assert.IsNull(colecao.Features[0].Geometry?.Coordinates);

            Assert.AreEqual("way/100", colecao.Features[1].Id);
            Assert.AreEqual("LineString", colecao.Features[1].Geometry?.Type);
            Assert.AreEqual(2, colecao.Features[1].Geometry?.Coordinates?.Length);
        }
    }
}

