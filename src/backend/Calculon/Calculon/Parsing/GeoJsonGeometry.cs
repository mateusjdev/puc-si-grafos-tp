using System.Text.Json;
using System.Text.Json.Serialization;

namespace Calculon.Parsing
{
    /// <summary>
    /// Representa o bloco <c>geometry</c> de uma feature GeoJSON (RFC 7946).
    /// </summary>
    public class GeoJsonGeometry
    {
        /// <summary>
        /// Tipo geométrico da feição (espera-se <c>LineString</c> para segmentos viários).
        /// </summary>
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        /// <summary>
        /// Sequência ordenada de coordenadas no padrão GeoJSON <c>[longitude, latitude]</c>
        /// (com suporte opcional a altitude como terceiro elemento).
        /// </summary>
        [JsonPropertyName("coordinates")]
        [JsonConverter(typeof(LineStringCoordinatesJsonConverter))]
        public double[][]? Coordinates { get; set; }
    }

    /// <summary>
    /// Conversor JSON resiliente para o campo <c>coordinates</c>.
    /// Converte arranjos bidimensionais numéricos (<c>LineString</c>) em <c>double[][]</c>
    /// e retorna <c>null</c> para outros formatos geométricos (como <c>Point</c> ou <c>Polygon</c>),
    /// permitindo que a validação semântica trate ou descarte a feição individualmente.
    /// </summary>
    internal sealed class LineStringCoordinatesJsonConverter : JsonConverter<double[][]?>
    {
        public override double[][]? Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return null;
            }

            using JsonDocument doc = JsonDocument.ParseValue(ref reader);
            JsonElement root = doc.RootElement;

            if (root.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            int quantidadePontos = root.GetArrayLength();
            var coordenadas = new double[quantidadePontos][];

            int indicePonto = 0;
            foreach (JsonElement elementoPonto in root.EnumerateArray())
            {
                if (elementoPonto.ValueKind != JsonValueKind.Array)
                {
                    return null;
                }

                int dimensao = elementoPonto.GetArrayLength();
                var ponto = new double[dimensao];

                int indiceEixo = 0;
                foreach (JsonElement valor in elementoPonto.EnumerateArray())
                {
                    if (valor.ValueKind != JsonValueKind.Number || !valor.TryGetDouble(out double numero))
                    {
                        return null;
                    }

                    ponto[indiceEixo++] = numero;
                }

                coordenadas[indicePonto++] = ponto;
            }

            return coordenadas;
        }

        public override void Write(
            Utf8JsonWriter writer,
            double[][]? value,
            JsonSerializerOptions options)
        {
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            writer.WriteStartArray();
            foreach (double[] ponto in value)
            {
                writer.WriteStartArray();
                foreach (double eixo in ponto)
                {
                    writer.WriteNumberValue(eixo);
                }

                writer.WriteEndArray();
            }

            writer.WriteEndArray();
        }
    }
}

