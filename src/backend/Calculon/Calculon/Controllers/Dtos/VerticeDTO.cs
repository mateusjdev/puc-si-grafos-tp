using System.Text.Json.Serialization;
using Calculon.Geoprocessamento;

namespace Calculon.Controllers.Dtos
{
    /// <summary>
    /// Representação de um vértice retornado por <c>GET /no-mais-proximo</c>.
    /// Inclui <c>latitude</c>/<c>longitude</c> no nível raiz (consumo direto pelo frontend)
    /// e <c>coordenadas</c> aninhado (compatibilidade com <c>docs/api/main.tsp</c>).
    /// </summary>
    public sealed record VerticeDTO(
        [property: JsonPropertyName("id")] long Id,
        [property: JsonPropertyName("latitude")] double Latitude,
        [property: JsonPropertyName("longitude")] double Longitude,
        [property: JsonPropertyName("coordenadas")] Coordenadas Coordenadas,
        [property: JsonPropertyName("nomeRua"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? NomeRua = null);
}
