using System.Text.Json.Serialization;

namespace Calculon.Controllers.Dtos
{
    /// <summary>
    /// Resposta de erro de domínio ou desconexão (<c>400 Bad Request</c>) de <c>POST /calcular-rota</c>.
    /// </summary>
    public sealed record RotaInvalidaDTO(
        [property: JsonPropertyName("sucesso")] bool Sucesso,
        [property: JsonPropertyName("conectado")] bool Conectado,
        [property: JsonPropertyName("mensagem")] string Mensagem,
        [property: JsonPropertyName("algoritmo")] string Algoritmo,
        [property: JsonPropertyName("criterio")] string Criterio);
}
