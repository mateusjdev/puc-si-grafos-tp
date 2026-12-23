using System.Text;

namespace Calculon.Geoprocessamento
{
    /// <summary>
    /// Representação compacta de um vértice serializado em chunk binário (<c>.bin</c>).
    /// </summary>
    public readonly record struct VerticeChunkBinario(long Id, double Latitude, double Longitude);

    /// <summary>
    /// Representação compacta de uma aresta direcionada serializada em chunk binário (<c>.bin</c>).
    /// </summary>
    public readonly record struct ArestaChunkBinario(
        long OrigemId,
        long DestinoId,
        double Distancia,
        double Tempo,
        double VelocidadeMaxima,
        int QuantidadeFaixas,
        string TipoVia);

    /// <summary>
    /// Cabeçalho lido de um arquivo de chunk binário (<c>chunk_{linha}_{coluna}.bin</c>).
    /// </summary>
    public readonly record struct CabecalhoChunkBinario(
        int Versao,
        int Linha,
        int Coluna,
        int TotalVertices,
        int TotalArestas);

    /// <summary>
    /// Serializador e desserializador streaming do formato binário compacto de chunks (<c>CCHK</c> v1).
    /// </summary>
    public static class ChunkBinarioCodec
    {
        public const string FormatoBinario = "bin";
        public const string FormatoJson = "json";
        public const int VersaoFormatoAtual = 1;

        private static readonly byte[] MagicBytes = "CCHK"u8.ToArray();

        /// <summary>
        /// Escreve um chunk binário em disco usando buffer sequencial.
        /// </summary>
        public static void EscreverArquivo(
            string caminhoArquivo,
            int linha,
            int coluna,
            IReadOnlyCollection<VerticeChunkBinario> vertices,
            IReadOnlyCollection<ArestaChunkBinario> arestas)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(caminhoArquivo);
            ArgumentNullException.ThrowIfNull(vertices);
            ArgumentNullException.ThrowIfNull(arestas);

            using var stream = new FileStream(
                caminhoArquivo,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 64 * 1024,
                FileOptions.SequentialScan);

            Escrever(stream, linha, coluna, vertices, arestas);
        }

        /// <summary>
        /// Serializa o cabeçalho, vértices e arestas de um chunk em formato binário little-endian.
        /// </summary>
        public static void Escrever(
            Stream stream,
            int linha,
            int coluna,
            IReadOnlyCollection<VerticeChunkBinario> vertices,
            IReadOnlyCollection<ArestaChunkBinario> arestas)
        {
            ArgumentNullException.ThrowIfNull(stream);
            ArgumentNullException.ThrowIfNull(vertices);
            ArgumentNullException.ThrowIfNull(arestas);

            using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);

            writer.Write(MagicBytes);
            writer.Write(VersaoFormatoAtual);
            writer.Write(linha);
            writer.Write(coluna);
            writer.Write(vertices.Count);
            writer.Write(arestas.Count);

            foreach (VerticeChunkBinario v in vertices)
            {
                writer.Write(v.Id);
                writer.Write(v.Latitude);
                writer.Write(v.Longitude);
            }

            foreach (ArestaChunkBinario a in arestas)
            {
                writer.Write(a.OrigemId);
                writer.Write(a.DestinoId);
                writer.Write(a.Distancia);
                writer.Write(a.Tempo);
                writer.Write(a.VelocidadeMaxima);
                writer.Write(a.QuantidadeFaixas);
                writer.Write(a.TipoVia ?? string.Empty);
            }

            writer.Flush();
        }

        /// <summary>
        /// Lê um chunk binário em disco de forma streaming, invocando callbacks por vértice e por aresta
        /// sem alocar listas intermediárias do chunk inteiro.
        /// </summary>
        public static CabecalhoChunkBinario LerArquivo(
            string caminhoArquivo,
            Action<VerticeChunkBinario> aoLerVertice,
            Action<ArestaChunkBinario> aoLerAresta)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(caminhoArquivo);
            ArgumentNullException.ThrowIfNull(aoLerVertice);
            ArgumentNullException.ThrowIfNull(aoLerAresta);

            using var stream = new FileStream(
                caminhoArquivo,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 64 * 1024,
                FileOptions.SequentialScan);

            return Ler(stream, aoLerVertice, aoLerAresta);
        }

        /// <summary>
        /// Lê um chunk binário de um <see cref="Stream"/> validando magic (<c>CCHK</c>) e versão.
        /// </summary>
        public static CabecalhoChunkBinario Ler(
            Stream stream,
            Action<VerticeChunkBinario> aoLerVertice,
            Action<ArestaChunkBinario> aoLerAresta)
        {
            ArgumentNullException.ThrowIfNull(stream);
            ArgumentNullException.ThrowIfNull(aoLerVertice);
            ArgumentNullException.ThrowIfNull(aoLerAresta);

            using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);

            try
            {
                byte[] magic = reader.ReadBytes(MagicBytes.Length);
                if (magic.Length != MagicBytes.Length || !magic.AsSpan().SequenceEqual(MagicBytes))
                {
                    throw new InvalidDataException(
                        "Assinatura (magic) inválida no arquivo de chunk binário; esperado 'CCHK'.");
                }

                int versao = reader.ReadInt32();
                if (versao != VersaoFormatoAtual)
                {
                    throw new InvalidDataException(
                        $"Versão de chunk binário não suportada: {versao}. Esperada versão {VersaoFormatoAtual}.");
                }

                int linha = reader.ReadInt32();
                int coluna = reader.ReadInt32();
                int totalVertices = reader.ReadInt32();
                int totalArestas = reader.ReadInt32();

                if (totalVertices < 0 || totalArestas < 0)
                {
                    throw new InvalidDataException(
                        $"Contagens negativas no cabeçalho do chunk ({linha}, {coluna}): vértices={totalVertices}, arestas={totalArestas}.");
                }

                for (int i = 0; i < totalVertices; i++)
                {
                    long id = reader.ReadInt64();
                    double lat = reader.ReadDouble();
                    double lon = reader.ReadDouble();
                    aoLerVertice(new VerticeChunkBinario(id, lat, lon));
                }

                for (int i = 0; i < totalArestas; i++)
                {
                    long origemId = reader.ReadInt64();
                    long destinoId = reader.ReadInt64();
                    double distancia = reader.ReadDouble();
                    double tempo = reader.ReadDouble();
                    double velocidadeMaxima = reader.ReadDouble();
                    int quantidadeFaixas = reader.ReadInt32();
                    string tipoVia = reader.ReadString();

                    aoLerAresta(new ArestaChunkBinario(
                        origemId,
                        destinoId,
                        distancia,
                        tempo,
                        velocidadeMaxima,
                        quantidadeFaixas,
                        tipoVia));
                }

                return new CabecalhoChunkBinario(versao, linha, coluna, totalVertices, totalArestas);
            }
            catch (EndOfStreamException ex)
            {
                throw new InvalidDataException(
                    "Arquivo de chunk binário truncado ou corrompido.",
                    ex);
            }
        }
    }
}
