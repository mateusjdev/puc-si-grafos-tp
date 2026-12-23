using System.Text;
using Calculon.Parsing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Calculon.Parsing.Tests
{
    [TestClass]
    public class GeoJsonStreamingReaderTests
    {
        private const string GeoJsonValido = """
        {
          "type": "FeatureCollection",
          "name": "bh_sample",
          "crs": { "type": "name", "properties": { "name": "urn:ogc:def:crs:OGC:1.3:CRS84" } },
          "features": [
            {
              "id": 101,
              "type": "Feature",
              "properties": {
                "highway": "primary",
                "maxspeed": "60",
                "oneway": "no",
                "lanes": "2"
              },
              "geometry": {
                "type": "LineString",
                "coordinates": [
                  [-43.9400, -19.9200],
                  [-43.9350, -19.9200]
                ]
              }
            },
            {
              "id": "way/202",
              "type": "Feature",
              "properties": {
                "highway": "residential"
              },
              "geometry": {
                "type": "LineString",
                "coordinates": [
                  [-43.9350, -19.9200],
                  [-43.9350, -19.9150]
                ]
              }
            }
          ]
        }
        """;

        [TestMethod]
        public void LerStream_GeoJsonValidoComBom_EnumeraTodasAsFeatures()
        {
            byte[] bom = { 0xEF, 0xBB, 0xBF };
            byte[] corpo = Encoding.UTF8.GetBytes(GeoJsonValido);
            byte[] completo = new byte[bom.Length + corpo.Length];
            Buffer.BlockCopy(bom, 0, completo, 0, bom.Length);
            Buffer.BlockCopy(corpo, 0, completo, bom.Length, corpo.Length);

            using var stream = new MemoryStream(completo);
            var leitor = new GeoJsonStreamingReader();

            List<GeoJsonFeature?> features = leitor.LerStream(stream).ToList();

            Assert.AreEqual(2, features.Count);
            Assert.AreEqual("101", features[0]?.Id);
            Assert.AreEqual("LineString", features[0]?.Geometry?.Type);
            Assert.AreEqual(2, features[0]?.Geometry?.Coordinates?.Length);
            Assert.AreEqual("way/202", features[1]?.Id);
        }

        [TestMethod]
        public void LerStream_BufferPequenoMultiplosBlocosECrescimentoDinamico_EnumeraCorretamente()
        {
            // Usa buffer inicial de 32 bytes para forçar múltiplas recargas e redimensionamento do ArrayPool.
            var leitor = new GeoJsonStreamingReader(tamanhoBufferInicial: 32);

            var sb = new StringBuilder();
            sb.Append("{\"type\":\"FeatureCollection\",\"features\":[");
            const int totalFeatures = 50;
            for (int i = 0; i < totalFeatures; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append($"{{\"id\":\"f-{i}\",\"type\":\"Feature\",\"properties\":{{\"highway\":\"residential\",\"name\":\"Rua {i} com descricao longa para ultrapassar o buffer inicial\"}},\"geometry\":{{\"type\":\"LineString\",\"coordinates\":[[-43.94,{(-19.92 + i * 0.0001).ToString(System.Globalization.CultureInfo.InvariantCulture)}],[-43.93,{(-19.92 + i * 0.0001).ToString(System.Globalization.CultureInfo.InvariantCulture)}]]}}}}");
            }
            sb.Append("]}");

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(sb.ToString()));
            List<GeoJsonFeature?> features = leitor.LerStream(stream).ToList();

            Assert.AreEqual(totalFeatures, features.Count);
            Assert.AreEqual("f-0", features[0]?.Id);
            Assert.AreEqual($"f-{totalFeatures - 1}", features[^1]?.Id);
        }

        [TestMethod]
        public void LerStream_TypeDepoisDeFeatures_ValidaComSucesso()
        {
            const string json = """
            {
              "features": [
                {
                  "id": "1",
                  "type": "Feature",
                  "properties": { "highway": "primary" },
                  "geometry": { "type": "LineString", "coordinates": [[-43.94, -19.92], [-43.93, -19.92]] }
                }
              ],
              "type": "FeatureCollection"
            }
            """;

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
            var leitor = new GeoJsonStreamingReader(tamanhoBufferInicial: 64);

            List<GeoJsonFeature?> features = leitor.LerStream(stream).ToList();
            Assert.AreEqual(1, features.Count);
            Assert.AreEqual("1", features[0]?.Id);
        }

        [TestMethod]
        public void LerStream_JsonMalformadoOuTruncado_LancaFormatoGeoJsonInvalidoException()
        {
            var leitor = new GeoJsonStreamingReader(tamanhoBufferInicial: 64);

            string[] invalidos =
            {
                "",
                "{ \"type\": \"FeatureCollection\", \"features\": [ { \"id\": 1 ",
                "{ \"type\": \"FeatureCollection\", \"features\": [ { invalid } ] }",
                "[1, 2, 3]"
            };

            foreach (string json in invalidos)
            {
                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
                Assert.ThrowsException<FormatoGeoJsonInvalidoException>(() =>
                    leitor.LerStream(stream).ToList());
            }
        }

        [TestMethod]
        public void LerStream_TipoRaizInvalidoOuSemFeatures_LancaFormatoGeoJsonInvalidoException()
        {
            var leitor = new GeoJsonStreamingReader();

            const string tipoErrado = """{ "type": "Feature", "features": [] }""";
            using (var s1 = new MemoryStream(Encoding.UTF8.GetBytes(tipoErrado)))
            {
                Assert.ThrowsException<FormatoGeoJsonInvalidoException>(() =>
                    leitor.LerStream(s1).ToList());
            }

            const string semFeatures = """{ "type": "FeatureCollection" }""";
            using (var s2 = new MemoryStream(Encoding.UTF8.GetBytes(semFeatures)))
            {
                Assert.ThrowsException<FormatoGeoJsonInvalidoException>(() =>
                    leitor.LerStream(s2).ToList());
            }

            const string featuresNaoArray = """{ "type": "FeatureCollection", "features": {} }""";
            using (var s3 = new MemoryStream(Encoding.UTF8.GetBytes(featuresNaoArray)))
            {
                Assert.ThrowsException<FormatoGeoJsonInvalidoException>(() =>
                    leitor.LerStream(s3).ToList());
            }
        }

        [TestMethod]
        public void LerArquivo_ArquivoInexistente_LancaArquivoGeoJsonNaoEncontradoException()
        {
            var leitor = new GeoJsonStreamingReader();
            string caminho = Path.Combine(Path.GetTempPath(), $"nao_existe_{Guid.NewGuid():N}.geojson");

            Assert.ThrowsException<ArquivoGeoJsonNaoEncontradoException>(() =>
                leitor.LerArquivo(caminho));
        }
    }
}
