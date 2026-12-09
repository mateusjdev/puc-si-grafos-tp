namespace Calculon.Controllers.Dtos
{
    public sealed record VerticeMalhaDTO(
        long Id,
        double Latitude,
        double Longitude);

    public sealed record ArestaMalhaDTO(
        long OrigemId,
        long DestinoId);

    public sealed record MalhaCarregadaDTO(
        long TotalVertices,
        long TotalArestas,
        IReadOnlyList<VerticeMalhaDTO> Vertices,
        IReadOnlyList<ArestaMalhaDTO> Arestas);
}
