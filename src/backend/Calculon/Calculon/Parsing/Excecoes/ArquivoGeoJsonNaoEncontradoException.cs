namespace Calculon.Parsing
{
    /// <summary>
    /// Exceção lançada quando o arquivo <c>.geojson</c> informado não existe ou não pode ser localizado.
    /// </summary>
    public class ArquivoGeoJsonNaoEncontradoException : GeoJsonParseException
    {
        /// <summary>
        /// Caminho do arquivo que não foi encontrado.
        /// </summary>
        public string CaminhoArquivo { get; }

        public ArquivoGeoJsonNaoEncontradoException(string caminhoArquivo)
            : base($"Arquivo GeoJSON não encontrado: '{caminhoArquivo}'.")
        {
            CaminhoArquivo = caminhoArquivo;
        }

        public ArquivoGeoJsonNaoEncontradoException(string caminhoArquivo, string mensagem)
            : base(mensagem)
        {
            CaminhoArquivo = caminhoArquivo;
        }

        public ArquivoGeoJsonNaoEncontradoException(
            string caminhoArquivo,
            string mensagem,
            Exception innerException)
            : base(mensagem, innerException)
        {
            CaminhoArquivo = caminhoArquivo;
        }
    }
}

