namespace Calculon.Parsing
{
    /// <summary>
    /// Exceção lançada quando a geometria de uma feature está ausente, não é <c>LineString</c>,
    /// possui menos de dois pontos ou contém coordenadas fora dos limites geográficos válidos.
    /// </summary>
    public class GeometriaInvalidaException : GeoJsonParseException
    {
        /// <summary>
        /// Tipo de geometria encontrado na feature inválida, quando disponível.
        /// </summary>
        public string? TipoGeometria { get; }

        public GeometriaInvalidaException(
            string mensagem,
            string? tipoGeometria = null,
            string? featureId = null)
            : base(mensagem, featureId)
        {
            TipoGeometria = tipoGeometria;
        }
    }
}

