using System.Text.Json.Serialization;
using Calculon.Geoprocessamento;

namespace Calculon.Controllers.Dtos
{
    /// <summary>
    /// Payload de entrada de <c>POST /calcular-rota</c>.
    /// Aceita <c>verticeIds</c> (fluxo preferencial, reutilizando os IDs retornados por
    /// <c>GET /no-mais-proximo</c>) ou <c>pontos</c> (fallback por coordenadas).
    /// </summary>
    public sealed record CalcularRotaRequestDTO(
        [property: JsonPropertyName("verticeIds")] IReadOnlyList<long>? VerticeIds = null,
        [property: JsonPropertyName("pontos")] IReadOnlyList<Coordenadas>? Pontos = null,
        [property: JsonPropertyName("criterio")] string Criterio = "Distancia",
        [property: JsonPropertyName("algoritmo")] string Algoritmo = "Dijkstra",
        [property: JsonPropertyName("retornarAOrigem")] bool RetornarAOrigem = false);
}
