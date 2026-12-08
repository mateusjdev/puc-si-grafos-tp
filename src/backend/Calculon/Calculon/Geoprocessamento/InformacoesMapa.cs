using System.Text.Json.Serialization;

namespace Calculon.Geoprocessamento
{
    /// <summary>
    /// Metadados globais da malha viária para exibição na API.
    /// </summary>
    public record InformacoesMapa(
        [property: JsonPropertyName("totalVertices")] long TotalVertices,
        [property: JsonPropertyName("totalArestas")] long TotalArestas,
        [property: JsonPropertyName("boundingBox")] BoundingBox BoundingBox);
}
