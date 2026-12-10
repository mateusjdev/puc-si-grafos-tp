namespace Calculon.Parsing
{
    /// <summary>
    /// Exceção base para falhas ocorridas durante a leitura, validação ou transformação de arquivos GeoJSON.
    /// </summary>
    public class GeoJsonParseException : Exception
    {
        /// <summary>
        /// Identificador da feature do OpenStreetMap associada ao erro, quando disponível.
        /// </summary>
        public string? FeatureId { get; }

        public GeoJsonParseException(string mensagem, string? featureId = null)
            : base(mensagem)
        {
            FeatureId = featureId;
        }

        public GeoJsonParseException(string mensagem, Exception innerException, string? featureId = null)
            : base(mensagem, innerException)
        {
            FeatureId = featureId;
        }
    }
}

