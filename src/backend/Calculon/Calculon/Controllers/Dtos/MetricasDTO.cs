using System.Text.Json.Serialization;

namespace Calculon.Controllers.Dtos
{
    /// <summary>
    /// Métricas de desempenho e instrumentação retornadas no cálculo de rota.
    /// </summary>
    public sealed record MetricasDTO(
        [property: JsonPropertyName("tempoExecucaoMs")] double TempoExecucaoMs,
        [property: JsonPropertyName("verticesVisitados")] long VerticesVisitados,
        [property: JsonPropertyName("arestasExploradas")] long ArestasExploradas,
        [property: JsonPropertyName("relaxamentosBemSucedidos")] long RelaxamentosBemSucedidos,
        [property: JsonPropertyName("memoriaEstimadaKB")] double MemoriaEstimadaKB,
        [property: JsonPropertyName("tempoTotalRequisicaoMs"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? TempoTotalRequisicaoMs = null,
        [property: JsonPropertyName("conectividadeAlgoritmo"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ConectividadeAlgoritmo = null);
}
