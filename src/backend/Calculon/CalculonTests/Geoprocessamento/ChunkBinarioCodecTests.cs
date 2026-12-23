using Calculon.Geoprocessamento;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Calculon.Geoprocessamento.Tests
{
    [TestClass]
    public class ChunkBinarioCodecTests
    {
        [TestMethod]
        public void EscreverELer_RoundTripPreservaCabecalhoVerticesEArestas()
        {
            var verticesEntrada = new List<VerticeChunkBinario>
            {
                new(1001L, -19.920800, -43.937800),
                new(1002L, -19.915000, -43.930000),
                new(1003L, -19.910000, -43.925000)
            };

            var arestasEntrada = new List<ArestaChunkBinario>
            {
                new(1001L, 1002L, 845.5, 50.73, 60.0 / 3.6, 2, "primary"),
                new(1002L, 1003L, 712.25, 85.47, 30.0 / 3.6, -1, "residential")
            };

            using var stream = new MemoryStream();
            ChunkBinarioCodec.Escrever(stream, linha: 3, coluna: 7, verticesEntrada, arestasEntrada);

            stream.Position = 0;
            var verticesLidos = new List<VerticeChunkBinario>();
            var arestasLidas = new List<ArestaChunkBinario>();

            CabecalhoChunkBinario cabecalho = ChunkBinarioCodec.Ler(
                stream,
                verticesLidos.Add,
                arestasLidas.Add);

            Assert.AreEqual(ChunkBinarioCodec.VersaoFormatoAtual, cabecalho.Versao);
            Assert.AreEqual(3, cabecalho.Linha);
            Assert.AreEqual(7, cabecalho.Coluna);
            Assert.AreEqual(verticesEntrada.Count, cabecalho.TotalVertices);
            Assert.AreEqual(arestasEntrada.Count, cabecalho.TotalArestas);

            CollectionAssert.AreEqual(verticesEntrada, verticesLidos);
            CollectionAssert.AreEqual(arestasEntrada, arestasLidas);
        }

        [TestMethod]
        public void Ler_MagicInvalidoOuVersaoIncompativelOuTruncado_LancaInvalidDataException()
        {
            using (var magicInvalido = new MemoryStream("NOPE\x01\0\0\0"u8.ToArray()))
            {
                Assert.ThrowsException<InvalidDataException>(() =>
                    ChunkBinarioCodec.Ler(magicInvalido, _ => { }, _ => { }));
            }

            using (var versaoInvalida = new MemoryStream())
            {
                using (var w = new BinaryWriter(versaoInvalida, System.Text.Encoding.UTF8, leaveOpen: true))
                {
                    w.Write("CCHK"u8.ToArray());
                    w.Write(99);
                    w.Write(0);
                    w.Write(0);
                    w.Write(0);
                    w.Write(0);
                }

                versaoInvalida.Position = 0;
                Assert.ThrowsException<InvalidDataException>(() =>
                    ChunkBinarioCodec.Ler(versaoInvalida, _ => { }, _ => { }));
            }

            using (var truncado = new MemoryStream())
            {
                ChunkBinarioCodec.Escrever(
                    truncado,
                    0,
                    0,
                    new[] { new VerticeChunkBinario(1L, -19.9, -43.9) },
                    Array.Empty<ArestaChunkBinario>());

                // Corta o último byte
                byte[] bytesTruncados = truncado.ToArray()[..^4];
                using var streamTruncado = new MemoryStream(bytesTruncados);
                Assert.ThrowsException<InvalidDataException>(() =>
                    ChunkBinarioCodec.Ler(streamTruncado, _ => { }, _ => { }));
            }
        }
    }
}
