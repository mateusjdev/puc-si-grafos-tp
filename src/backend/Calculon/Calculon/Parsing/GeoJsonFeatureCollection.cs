using System.Text.Json.Serialization;

namespace Calculon.Parsing
{
    /// <summary>
    /// Representa o objeto raiz <c>FeatureCollection</c> de um arquivo GeoJSON (RFC 7946).
    /// </summary>
    public class GeoJsonFeatureCollection
    {
        /// <summary>
        /// Tipo do objeto raiz (deve ser <c>FeatureCollection</c>).
        /// </summary>
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        /// <summary>
        /// Lista de feições geográficas presentes na coleção.
        /// </summary>
        [JsonPropertyName("features")]
        public List<GeoJsonFeature>? Features { get; set; }
    }
}

