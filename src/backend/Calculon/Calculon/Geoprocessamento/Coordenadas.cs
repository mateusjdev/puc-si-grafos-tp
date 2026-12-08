using System.Text.Json.Serialization;

namespace Calculon.Geoprocessamento
{
    /// <summary>
    /// Representa uma coordenada geográfica no sistema WGS84.
    /// </summary>
    /// <param name="Longitude">Longitude em graus decimais.</param>
    /// <param name="Latitude">Latitude em graus decimais.</param>
    public record Coordenadas(
        [property: JsonPropertyName("longitude")] double Longitude,
        [property: JsonPropertyName("latitude")] double Latitude);
}
