using System.Text.Json;
using Calculon.Core;

namespace Calculon.Geoprocessamento
{
    /// <summary>
    /// Gera arquivos <c>mapa_info.json</c> e <c>chunk_{linha}_{coluna}.json</c>
    /// representando uma malha viária planar ortogonal sobre a área geográfica de Belo Horizonte.
    /// Utilizado em ambiente de desenvolvimento/preview e em testes automatizados.
    /// </summary>
    public static class GeradorMalhaBhMock
    {
        public static readonly BoundingBox BoundingBoxBh = new(
            MinLat: -20.0150,
            MaxLat: -19.8100,
            MinLong: -44.0450,
            MaxLong: -43.8600);

        private static readonly JsonSerializerOptions OpcoesJson = new()
        {
            WriteIndented = true
        };

        /// <summary>
        /// Garante que o diretório informado contenha uma malha mockada de BH válida
        /// (<c>mapa_info.json</c> e chunks). Se <c>mapa_info.json</c> já existir e
        /// <paramref name="forcarRegeneracao"/> for <c>false</c>, reutiliza os arquivos existentes.
        /// </summary>
        public static string GarantirMalhaEmDiretorio(
            string diretorio,
            int numLinhas = 20,
            int numColunas = 20,
            int blocosLinhas = 4,
            int blocosColunas = 4,
            bool forcarRegeneracao = false)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(diretorio);

            string caminhoMapaInfo = Path.Combine(diretorio, "mapa_info.json");
            if (!forcarRegeneracao && File.Exists(caminhoMapaInfo))
            {
                return diretorio;
            }

            GerarEmDiretorio(diretorio, numLinhas, numColunas, blocosLinhas, blocosColunas);
            return diretorio;
        }

        /// <summary>
        /// Gera os arquivos <c>mapa_info.json</c> e <c>chunk_{linha}_{coluna}.json</c>
        /// no diretório especificado.
        /// </summary>
        public static MalhaBhGerada GerarEmDiretorio(
            string diretorio,
            int numLinhas = 20,
            int numColunas = 20,
            int blocosLinhas = 4,
            int blocosColunas = 4)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(diretorio);

            if (numLinhas < 2 || numColunas < 2)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(numLinhas),
                    "A grade planar deve ter ao menos 2 linhas e 2 colunas.");
            }

            if (blocosLinhas < 1 || blocosColunas < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(blocosLinhas),
                    "A grade de chunks deve ter ao menos 1 linha e 1 coluna.");
            }

            Directory.CreateDirectory(diretorio);

            double alturaCelulaLat = (BoundingBoxBh.MaxLat - BoundingBoxBh.MinLat) / blocosLinhas;
            double larguraCelulaLong = (BoundingBoxBh.MaxLong - BoundingBoxBh.MinLong) / blocosColunas;

            var verticesPorCoordenadaGrid = new Vertice[numLinhas, numColunas];
            var blocoPorVerticeId = new Dictionary<long, (int Linha, int Coluna)>();
            var verticesPorBloco = new Dictionary<(int Linha, int Coluna), Dictionary<long, Vertice>>();
            var arestasPorBloco = new Dictionary<(int Linha, int Coluna), List<ArestaGerada>>();

            for (int bl = 0; bl < blocosLinhas; bl++)
            {
                for (int bc = 0; bc < blocosColunas; bc++)
                {
                    verticesPorBloco[(bl, bc)] = new Dictionary<long, Vertice>();
                    arestasPorBloco[(bl, bc)] = new List<ArestaGerada>();
                }
            }

            long proximoId = 1;
            for (int r = 0; r < numLinhas; r++)
            {
                double lat = r == numLinhas - 1
                    ? BoundingBoxBh.MaxLat
                    : BoundingBoxBh.MinLat + (r * (BoundingBoxBh.MaxLat - BoundingBoxBh.MinLat) / (numLinhas - 1));

                for (int c = 0; c < numColunas; c++)
                {
                    double lon = c == numColunas - 1
                        ? BoundingBoxBh.MaxLong
                        : BoundingBoxBh.MinLong + (c * (BoundingBoxBh.MaxLong - BoundingBoxBh.MinLong) / (numColunas - 1));

                    var vertice = new Vertice(proximoId++, lat, lon);
                    verticesPorCoordenadaGrid[r, c] = vertice;

                    (int Linha, int Coluna) bloco = ResolverBloco(
                        lat,
                        lon,
                        alturaCelulaLat,
                        larguraCelulaLong,
                        blocosLinhas,
                        blocosColunas);

                    blocoPorVerticeId[vertice.Id] = bloco;
                    verticesPorBloco[bloco][vertice.Id] = vertice;
                }
            }

            long totalArestas = 0;
            for (int r = 0; r < numLinhas; r++)
            {
                for (int c = 0; c < numColunas; c++)
                {
                    // Conexão horizontal Leste-Oeste: (r, c) <-> (r, c + 1)
                    if (c + 1 < numColunas)
                    {
                        Vertice a = verticesPorCoordenadaGrid[r, c];
                        Vertice b = verticesPorCoordenadaGrid[r, c + 1];
                        bool maoUnica = (r + c) % 3 == 0;

                        if (!maoUnica || r % 2 == 0)
                        {
                            RegistrarAresta(a, b, r, c, blocoPorVerticeId, verticesPorBloco, arestasPorBloco);
                            totalArestas++;
                        }

                        if (!maoUnica || r % 2 != 0)
                        {
                            RegistrarAresta(b, a, r, c + 1, blocoPorVerticeId, verticesPorBloco, arestasPorBloco);
                            totalArestas++;
                        }
                    }

                    // Conexão vertical Norte-Sul: (r, c) <-> (r + 1, c)
                    if (r + 1 < numLinhas)
                    {
                        Vertice sul = verticesPorCoordenadaGrid[r, c];
                        Vertice norte = verticesPorCoordenadaGrid[r + 1, c];
                        bool maoUnica = (r + c) % 4 == 0;

                        if (!maoUnica || c % 2 == 0)
                        {
                            RegistrarAresta(sul, norte, r, c, blocoPorVerticeId, verticesPorBloco, arestasPorBloco);
                            totalArestas++;
                        }

                        if (!maoUnica || c % 2 != 0)
                        {
                            RegistrarAresta(norte, sul, r + 1, c, blocoPorVerticeId, verticesPorBloco, arestasPorBloco);
                            totalArestas++;
                        }
                    }
                }
            }

            long totalVertices = (long)numLinhas * numColunas;

            var mapaInfoPayload = new
            {
                totalVertices,
                totalArestas,
                boundingBox = new
                {
                    minLat = BoundingBoxBh.MinLat,
                    maxLat = BoundingBoxBh.MaxLat,
                    minLong = BoundingBoxBh.MinLong,
                    maxLong = BoundingBoxBh.MaxLong
                },
                linhas = blocosLinhas,
                colunas = blocosColunas,
                alturaCelulaLat,
                larguraCelulaLong
            };

            File.WriteAllText(
                Path.Combine(diretorio, "mapa_info.json"),
                JsonSerializer.Serialize(mapaInfoPayload, OpcoesJson));

            for (int bl = 0; bl < blocosLinhas; bl++)
            {
                for (int bc = 0; bc < blocosColunas; bc++)
                {
                    var bloco = (bl, bc);
                    var chunkPayload = new
                    {
                        linha = bl,
                        coluna = bc,
                        vertices = verticesPorBloco[bloco].Values
                            .OrderBy(v => v.Id)
                            .Select(v => new
                            {
                                id = v.Id,
                                latitude = v.Latitude,
                                longitude = v.Longitude
                            })
                            .ToList(),
                        arestas = arestasPorBloco[bloco]
                            .Select(e => new
                            {
                                origemId = e.OrigemId,
                                destinoId = e.DestinoId,
                                distancia = e.Distancia,
                                tempo = e.Tempo,
                                velocidadeMaxima = e.VelocidadeMaxima,
                                tipoVia = e.TipoVia,
                                quantidadeFaixas = e.QuantidadeFaixas
                            })
                            .ToList()
                    };

                    File.WriteAllText(
                        Path.Combine(diretorio, $"chunk_{bl}_{bc}.json"),
                        JsonSerializer.Serialize(chunkPayload, OpcoesJson));
                }
            }

            return new MalhaBhGerada(
                diretorio,
                totalVertices,
                totalArestas,
                blocosLinhas,
                blocosColunas,
                verticesPorCoordenadaGrid,
                blocoPorVerticeId,
                verticesPorBloco,
                arestasPorBloco);
        }

        public static (int Linha, int Coluna) ResolverBloco(
            double lat,
            double lon,
            double alturaCelulaLat,
            double larguraCelulaLong,
            int blocosLinhas,
            int blocosColunas)
        {
            int linha = Math.Clamp(
                (int)Math.Floor((lat - BoundingBoxBh.MinLat) / alturaCelulaLat),
                0,
                blocosLinhas - 1);
            int coluna = Math.Clamp(
                (int)Math.Floor((lon - BoundingBoxBh.MinLong) / larguraCelulaLong),
                0,
                blocosColunas - 1);

            return (linha, coluna);
        }

        private static void RegistrarAresta(
            Vertice origem,
            Vertice destino,
            int r,
            int c,
            Dictionary<long, (int Linha, int Coluna)> blocoPorVerticeId,
            Dictionary<(int Linha, int Coluna), Dictionary<long, Vertice>> verticesPorBloco,
            Dictionary<(int Linha, int Coluna), List<ArestaGerada>> arestasPorBloco)
        {
            (int Linha, int Coluna) blocoOrigem = blocoPorVerticeId[origem.Id];

            // Inclui o vértice de destino quando a aresta cruza a fronteira entre blocos.
            verticesPorBloco[blocoOrigem].TryAdd(destino.Id, destino);

            double distancia = CalculoGeodesico.CalcularDistanciaHaversineMetros(
                origem.Latitude,
                origem.Longitude,
                destino.Latitude,
                destino.Longitude);

            double velocidadeKmh = (r + c) % 2 == 0 ? 60.0 : 40.0;
            double tempoSegundos = 3.6 * distancia / velocidadeKmh;
            string tipoVia = velocidadeKmh >= 60.0 ? "secondary" : "residential";
            int faixas = velocidadeKmh >= 60.0 ? 2 : 1;

            arestasPorBloco[blocoOrigem].Add(new ArestaGerada(
                origem.Id,
                destino.Id,
                distancia,
                tempoSegundos,
                velocidadeKmh,
                tipoVia,
                faixas));
        }

        public sealed record ArestaGerada(
            long OrigemId,
            long DestinoId,
            double Distancia,
            double Tempo,
            double VelocidadeMaxima,
            string TipoVia,
            int QuantidadeFaixas);

        public sealed class MalhaBhGerada
        {
            public string Diretorio { get; }
            public long TotalVertices { get; }
            public long TotalArestas { get; }
            public int BlocosLinhas { get; }
            public int BlocosColunas { get; }
            public Vertice[,] GradeVertices { get; }
            public IReadOnlyDictionary<long, (int Linha, int Coluna)> BlocoPorVerticeId { get; }
            public IReadOnlyDictionary<(int Linha, int Coluna), Dictionary<long, Vertice>> VerticesPorBloco { get; }
            public IReadOnlyDictionary<(int Linha, int Coluna), List<ArestaGerada>> ArestasPorBloco { get; }

            public MalhaBhGerada(
                string diretorio,
                long totalVertices,
                long totalArestas,
                int blocosLinhas,
                int blocosColunas,
                Vertice[,] gradeVertices,
                IReadOnlyDictionary<long, (int Linha, int Coluna)> blocoPorVerticeId,
                IReadOnlyDictionary<(int Linha, int Coluna), Dictionary<long, Vertice>> verticesPorBloco,
                IReadOnlyDictionary<(int Linha, int Coluna), List<ArestaGerada>> arestasPorBloco)
            {
                Diretorio = diretorio;
                TotalVertices = totalVertices;
                TotalArestas = totalArestas;
                BlocosLinhas = blocosLinhas;
                BlocosColunas = blocosColunas;
                GradeVertices = gradeVertices;
                BlocoPorVerticeId = blocoPorVerticeId;
                VerticesPorBloco = verticesPorBloco;
                ArestasPorBloco = arestasPorBloco;
            }
        }
    }
}
