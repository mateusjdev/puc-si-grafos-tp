using System.Text.Json.Serialization;

namespace Calculon.Geoprocessamento
{
    internal sealed record BoundingBoxJsonDto
    {
        [JsonPropertyName("minLat")]
        public double MinLat { get; init; }

        [JsonPropertyName("maxLat")]
        public double MaxLat { get; init; }

        [JsonPropertyName("minLong")]
        public double MinLong { get; init; }

        [JsonPropertyName("maxLong")]
        public double MaxLong { get; init; }
    }

    internal sealed record MapaInfoJsonDto
    {
        [JsonPropertyName("totalVertices")]
        public long TotalVertices { get; init; }

        [JsonPropertyName("totalArestas")]
        public long TotalArestas { get; init; }

        [JsonPropertyName("boundingBox")]
        public BoundingBoxJsonDto? BoundingBox { get; init; }

        [JsonPropertyName("linhas")]
        public int Linhas { get; init; }

        [JsonPropertyName("colunas")]
        public int Colunas { get; init; }

        [JsonPropertyName("alturaCelulaLat")]
        public double AlturaCelulaLat { get; init; }

        [JsonPropertyName("larguraCelulaLong")]
        public double LarguraCelulaLong { get; init; }

        [JsonPropertyName("formato")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Formato { get; init; }

        [JsonPropertyName("versaoFormato")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? VersaoFormato { get; init; }
    }

    internal sealed record VerticeJsonDto
    {
        [JsonPropertyName("id")]
        public long Id { get; init; }

        [JsonPropertyName("latitude")]
        public double Latitude { get; init; }

        [JsonPropertyName("longitude")]
        public double Longitude { get; init; }
    }

    internal sealed record ArestaJsonDto
    {
        [JsonPropertyName("origemId")]
        public long OrigemId { get; init; }

        [JsonPropertyName("destinoId")]
        public long DestinoId { get; init; }

        [JsonPropertyName("distancia")]
        public double Distancia { get; init; }

        [JsonPropertyName("tempo")]
        public double Tempo { get; init; }

        [JsonPropertyName("velocidadeMaxima")]
        public double VelocidadeMaxima { get; init; }

        [JsonPropertyName("tipoVia")]
        public string TipoVia { get; init; } = string.Empty;

        [JsonPropertyName("quantidadeFaixas")]
        public int QuantidadeFaixas { get; init; } = -1;
    }

    internal sealed record ChunkJsonDto
    {
        [JsonPropertyName("linha")]
        public int Linha { get; init; }

        [JsonPropertyName("coluna")]
        public int Coluna { get; init; }

        [JsonPropertyName("vertices")]
        public List<VerticeJsonDto> Vertices { get; init; } = new();

        [JsonPropertyName("arestas")]
        public List<ArestaJsonDto> Arestas { get; init; } = new();
    }
}
