using System.Text.Json.Serialization;

namespace Calculon.Geoprocessamento
{
    /// <summary>
    /// Limites geográficos retangulares da área coberta pelo grafo.
    /// </summary>
    public record BoundingBox(
        [property: JsonPropertyName("minLat")] double MinLat,
        [property: JsonPropertyName("maxLat")] double MaxLat,
        [property: JsonPropertyName("minLong")] double MinLong,
        [property: JsonPropertyName("maxLong")] double MaxLong);
}
