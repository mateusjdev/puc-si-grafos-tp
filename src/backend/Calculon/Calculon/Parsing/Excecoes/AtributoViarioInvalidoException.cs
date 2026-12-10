namespace Calculon.Parsing
{
    /// <summary>
    /// Exceção lançada quando um atributo viário (<c>highway</c>, <c>oneway</c>, <c>maxspeed</c> ou <c>lanes</c>)
    /// apresenta valor ausente obrigatório ou malformado.
    /// </summary>
    public class AtributoViarioInvalidoException : GeoJsonParseException
    {
        /// <summary>
        /// Nome da tag viária que provocou a inconsistência.
        /// </summary>
        public string NomeAtributo { get; }

        public AtributoViarioInvalidoException(
            string nomeAtributo,
            string mensagem,
            string? featureId = null)
            : base(mensagem, featureId)
        {
            NomeAtributo = nomeAtributo;
        }
    }
}

