using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Calculon.Parsing
{
    /// <summary>
    /// Representa uma feição (<c>Feature</c>) individual de um arquivo GeoJSON (RFC 7946).
    /// </summary>
    public class GeoJsonFeature
    {
        /// <summary>
        /// Identificador opcional da feição no OpenStreetMap (aceita texto ou número no JSON).
        /// </summary>
        [JsonPropertyName("id")]
        [JsonConverter(typeof(FeatureIdJsonConverter))]
        public string? Id { get; set; }

        /// <summary>
        /// Tipo do objeto GeoJSON (espera-se <c>Feature</c>).
        /// </summary>
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        /// <summary>
        /// Geometria associada à feição.
        /// </summary>
        [JsonPropertyName("geometry")]
        public GeoJsonGeometry? Geometry { get; set; }

        /// <summary>
        /// Dicionário de tags e atributos viários provenientes do OpenStreetMap.
        /// </summary>
        [JsonPropertyName("properties")]
        public Dictionary<string, object?>? Properties { get; set; }
    }

    /// <summary>
    /// Conversor JSON para o campo <c>id</c> de uma feature, aceitando tanto string quanto número (RFC 7946 §3.2).
    /// </summary>
    internal sealed class FeatureIdJsonConverter : JsonConverter<string?>
    {
        public override string? Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            return reader.TokenType switch
            {
                JsonTokenType.Null => null,
                JsonTokenType.String => reader.GetString(),
                JsonTokenType.Number => reader.TryGetInt64(out long inteiro)
                    ? inteiro.ToString(CultureInfo.InvariantCulture)
                    : reader.GetDouble().ToString(CultureInfo.InvariantCulture),
                _ => JsonDocument.ParseValue(ref reader).RootElement.GetRawText()
            };
        }

        public override void Write(
            Utf8JsonWriter writer,
            string? value,
            JsonSerializerOptions options)
        {
            if (value is null)
            {
                writer.WriteNullValue();
            }
            else
            {
                writer.WriteStringValue(value);
            }
        }
    }
}

