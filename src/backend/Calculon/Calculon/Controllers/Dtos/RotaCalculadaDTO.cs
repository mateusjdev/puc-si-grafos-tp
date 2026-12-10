using System.Text.Json.Serialization;
using Calculon.Geoprocessamento;

namespace Calculon.Controllers.Dtos
{
    /// <summary>
    /// Resposta de sucesso (<c>200 OK</c>) de <c>POST /calcular-rota</c>.
    /// </summary>
    public sealed record RotaCalculadaDTO(
        [property: JsonPropertyName("sucesso")] bool Sucesso,
        [property: JsonPropertyName("conectado")] bool Conectado,
        [property: JsonPropertyName("distanciaTotalMetros")] double DistanciaTotalMetros,
        [property: JsonPropertyName("tempoTotalSegundos")] double TempoTotalSegundos,
        [property: JsonPropertyName("caminho")] IReadOnlyList<Coordenadas> Caminho,
        [property: JsonPropertyName("ordemVertices")] IReadOnlyList<long> OrdemVertices,
        [property: JsonPropertyName("metricas")] MetricasDTO Metricas,
        [property: JsonPropertyName("algoritmo")] string Algoritmo,
        [property: JsonPropertyName("criterio")] string Criterio);
}
