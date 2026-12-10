using System.Text;
using Calculon.Algoritmos;
using Calculon.Core;
using Calculon.Parsing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Calculon.Parsing.Tests
{
    [TestClass]
    public class GeoJsonParserTests
    {
        [TestMethod]
        public void ParseJson_ExemploDocumentacao_InverteLongitudeLatitudeEPopulaGrafo()
        {
            string geoJson = """
            {
              "type": "FeatureCollection",
              "features": [
                {
                  "type": "Feature",
                  "id": "way/4821901",
                  "geometry": {
                    "type": "LineString",
                    "coordinates": [
                      [-43.93780, -19.92080],
                      [-43.93695, -19.92145],
                      [-43.93610, -19.92210]
                    ]
                  },
                  "properties": {
                    "name": "Avenida Afonso Pena",
                    "highway": "primary",
                    "oneway": "yes",
                    "maxspeed": "60",
                    "lanes": "3"
                  }
                }
              ]
            }
            """;

            var parser = new GeoJsonParser();
            Grafo grafo = parser.ParseJson(geoJson);

            Assert.AreEqual(3, grafo.TotalVertices);
            Assert.AreEqual(2, grafo.ObterArestas().Count);

            Vertice primeiro = grafo.ObterVertice(1)!;
            Assert.AreEqual(-19.92080, primeiro.Latitude, 1e-6);
            Assert.AreEqual(-43.93780, primeiro.Longitude, 1e-6);

            List<Aresta> saindoDoPrimeiro = grafo.ObterVizinhos(1);
            Assert.AreEqual(1, saindoDoPrimeiro.Count);
            Assert.AreEqual(2, saindoDoPrimeiro[0].Destino.Id);
            Assert.AreEqual("primary", saindoDoPrimeiro[0].TipoVia);
            Assert.AreEqual(3, saindoDoPrimeiro[0].QuantidadeFaixas);

            // Como é mão única (oneway=yes), o último vértice não tem arestas de saída.
            Assert.AreEqual(0, grafo.ObterVizinhos(3).Count);
        }

        [TestMethod]
        public void ParseJson_IntersecaoEntreVias_DeduplicaVerticeEPermiteRoteamentoDijkstra()
        {
            string geoJson = """
            {
              "type": "FeatureCollection",
              "features": [
                {
                  "type": "Feature",
                  "id": "way/1",
                  "geometry": {
                    "type": "LineString",
                    "coordinates": [
                      [-43.937800, -19.920800],
                      [-43.936950, -19.921450]
                    ]
                  },
                  "properties": {
                    "highway": "primary",
                    "oneway": "yes",
                    "maxspeed": "60 km/h"
                  }
                },
                {
                  "type": "Feature",
                  "id": "way/2",
                  "geometry": {
                    "type": "LineString",
                    "coordinates": [
                      [-43.9369501, -19.9214501],
                      [-43.935500, -19.921450]
                    ]
                  },
                  "properties": {
                    "highway": "secondary"
                  }
                }
              ]
            }
            """;

            var parser = new GeoJsonParser();
            Grafo grafo = parser.ParseJson(geoJson);

            // O ponto de cruzamento (-19.921450, -43.936950) deve ser compartilhado -> 3 vértices no total.
            Assert.AreEqual(3, grafo.TotalVertices);
            // way/1 gera 1 aresta (mão única) + way/2 gera 2 arestas (mão dupla) = 3 arestas.
            Assert.AreEqual(3, grafo.ObterArestas().Count);

            // Valida integração direta com o motor de roteamento existente (DijkstraSolver).
            var dijkstra = new DijkstraSolver(ETipoPeso.Tempo, destino: 3);
            var resultado = (ResultadoCaminhoMinimo)dijkstra.Executar(grafo, origem: 1);

            List<long> caminho = resultado.CaminhoAte(3);
            CollectionAssert.AreEqual(new List<long> { 1, 2, 3 }, caminho);
            Assert.IsTrue(resultado.DistanciaAte(3) > 0.0 && !double.IsInfinity(resultado.DistanciaAte(3)));
        }

        [TestMethod]
        public void ParseJson_FiltraViasNaoVeicularesERespeitaOnewayReversoERotatoria()
        {
            string geoJson = """
            {
              "type": "FeatureCollection",
              "features": [
                {
                  "type": "Feature",
                  "id": "way/footway",
                  "geometry": {
                    "type": "LineString",
                    "coordinates": [[-43.930, -19.920], [-43.931, -19.921]]
                  },
                  "properties": { "highway": "footway" }
                },
                {
                  "type": "Feature",
                  "id": "way/building",
                  "geometry": {
                    "type": "Polygon",
                    "coordinates": [[[-43.930, -19.920], [-43.931, -19.920], [-43.931, -19.921], [-43.930, -19.920]]]
                  },
                  "properties": { "building": "yes" }
                },
                {
                  "type": "Feature",
                  "id": "way/reversa",
                  "geometry": {
                    "type": "LineString",
                    "coordinates": [[-43.940, -19.920], [-43.941, -19.920]]
                  },
                  "properties": { "highway": "residential", "oneway": "-1" }
                },
                {
                  "type": "Feature",
                  "id": "way/rotatoria",
                  "geometry": {
                    "type": "LineString",
                    "coordinates": [[-43.950, -19.920], [-43.951, -19.921]]
                  },
                  "properties": { "highway": "tertiary", "junction": "roundabout" }
                }
              ]
            }
            """;

            var parser = new GeoJsonParser();
            Grafo grafo = parser.ParseJson(geoJson);

            Assert.AreEqual(4, grafo.TotalVertices);
            Assert.AreEqual(2, grafo.ObterArestas().Count);

            // way/reversa: vértice 1 (-43.940) <- vértice 2 (-43.941)
            Assert.AreEqual(0, grafo.ObterVizinhos(1).Count);
            Assert.AreEqual(1, grafo.ObterVizinhos(2).Count);
            Assert.AreEqual(1, grafo.ObterVizinhos(2)[0].Destino.Id);

            // way/rotatoria: mão única direta vértice 3 -> vértice 4
            Assert.AreEqual(1, grafo.ObterVizinhos(3).Count);
            Assert.AreEqual(4, grafo.ObterVizinhos(3)[0].Destino.Id);
            Assert.AreEqual(0, grafo.ObterVizinhos(4).Count);
        }

        [TestMethod]
        public void ParseJson_ModoResilienteVsModoEstrito_ComFeatureInvalida()
        {
            string geoJson = """
            {
              "type": "FeatureCollection",
              "features": [
                {
                  "type": "Feature",
                  "id": "way/invalida",
                  "geometry": {
                    "type": "LineString",
                    "coordinates": [[-43.93780, -19.92080]]
                  },
                  "properties": { "highway": "primary" }
                },
                {
                  "type": "Feature",
                  "id": "way/valida",
                  "geometry": {
                    "type": "LineString",
                    "coordinates": [[-43.93780, -19.92080], [-43.93695, -19.92145]]
                  },
                  "properties": { "highway": "primary", "oneway": "yes" }
                }
              ]
            }
            """;

            var parserResiliente = new GeoJsonParser(modoEstrito: false);
            Grafo grafo = parserResiliente.ParseJson(geoJson);

            Assert.AreEqual(2, grafo.TotalVertices);
            Assert.AreEqual(1, grafo.ObterArestas().Count);
            Assert.AreEqual(1, parserResiliente.ErrosIgnorados.Count);
            Assert.IsInstanceOfType<GeometriaInvalidaException>(parserResiliente.ErrosIgnorados[0]);
            Assert.AreEqual("way/invalida", parserResiliente.ErrosIgnorados[0].FeatureId);

            var parserEstrito = new GeoJsonParser(modoEstrito: true);
            var ex = Assert.ThrowsException<GeometriaInvalidaException>(() => parserEstrito.ParseJson(geoJson));
            Assert.AreEqual("way/invalida", ex.FeatureId);
        }

        [TestMethod]
        public void ParseJson_SegmentoDegenerado_NaoCriaVerticesOrfaos()
        {
            string geoJson = """
            {
              "type": "FeatureCollection",
              "features": [
                {
                  "type": "Feature",
                  "id": "way/micro",
                  "geometry": {
                    "type": "LineString",
                    "coordinates": [[-43.93780001, -19.92080001], [-43.93780002, -19.92080002]]
                  },
                  "properties": { "highway": "residential" }
                }
              ]
            }
            """;

            var parser = new GeoJsonParser();
            Grafo grafo = parser.ParseJson(geoJson);

            Assert.AreEqual(0, grafo.TotalVertices);
            Assert.AreEqual(0, grafo.ObterArestas().Count);
        }

        [TestMethod]
        public void ParseArquivo_FluxoCompletoEmDisco_CarregaGrafoCorretamente()
        {
            string caminhoTemp = Path.Combine(Path.GetTempPath(), $"calculon_mapa_{Guid.NewGuid():N}.geojson");
            string geoJson = """
            {
              "type": "FeatureCollection",
              "features": [
                {
                  "type": "Feature",
                  "id": "way/10",
                  "geometry": {
                    "type": "LineString",
                    "coordinates": [[-43.93780, -19.92080], [-43.93695, -19.92145]]
                  },
                  "properties": {
                    "highway": "secondary",
                    "lanes": "2"
                  }
                }
              ]
            }
            """;

            try
            {
                File.WriteAllText(caminhoTemp, geoJson, Encoding.UTF8);
                var parser = new GeoJsonParser();
                Grafo grafo = parser.ParseArquivo(caminhoTemp);

                Assert.AreEqual(2, grafo.TotalVertices);
                Assert.AreEqual(2, grafo.ObterArestas().Count);
            }
            finally
            {
                if (File.Exists(caminhoTemp))
                {
                    File.Delete(caminhoTemp);
                }
            }
        }
    }
}

