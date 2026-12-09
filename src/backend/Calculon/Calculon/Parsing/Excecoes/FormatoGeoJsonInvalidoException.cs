namespace Calculon.Parsing
{
    /// <summary>
    /// Exceção lançada quando o conteúdo JSON está corrompido ou não segue a estrutura raiz <c>FeatureCollection</c> do GeoJSON (RFC 7946).
    /// </summary>
    public class FormatoGeoJsonInvalidoException : GeoJsonParseException
    {
        public FormatoGeoJsonInvalidoException(string mensagem, string? featureId = null)
            : base(mensagem, featureId)
        {
        }

        public FormatoGeoJsonInvalidoException(
            string mensagem,
            Exception innerException,
            string? featureId = null)
            : base(mensagem, innerException, featureId)
        {
        }
    }
}

