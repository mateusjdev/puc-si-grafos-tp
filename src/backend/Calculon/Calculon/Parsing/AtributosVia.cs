namespace Calculon.Parsing
{
    /// <summary>
    /// Encapsula os atributos viários normalizados extraídos das propriedades de uma feature OSM/GeoJSON.
    /// </summary>
    public class AtributosVia
    {
        /// <summary>
        /// Classificação viária normalizada (tag <c>highway</c>).
        /// </summary>
        public string TipoVia { get; }

        /// <summary>
        /// Sentido de circulação da via (tag <c>oneway</c> e regras implícitas do OSM).
        /// </summary>
        public SentidoVia Sentido { get; }

        /// <summary>
        /// Velocidade máxima da via em km/h (sempre estritamente positiva).
        /// </summary>
        public double VelocidadeMaxima { get; }

        /// <summary>
        /// Quantidade de faixas de rolamento (tag <c>lanes</c>), ou <c>null</c> quando não informada.
        /// </summary>
        public int? QuantidadeFaixas { get; }

        public AtributosVia(
            string tipoVia,
            SentidoVia sentido,
            double velocidadeMaxima,
            int? quantidadeFaixas = null)
        {
            if (string.IsNullOrWhiteSpace(tipoVia))
            {
                throw new ArgumentException("O tipo da via não pode ser nulo ou vazio.", nameof(tipoVia));
            }

            if (double.IsNaN(velocidadeMaxima) || double.IsInfinity(velocidadeMaxima) || velocidadeMaxima <= 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(velocidadeMaxima),
                    velocidadeMaxima,
                    "A velocidade máxima da via deve ser um valor finito maior que zero.");
            }

            if (quantidadeFaixas.HasValue && quantidadeFaixas.Value <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(quantidadeFaixas),
                    quantidadeFaixas,
                    "A quantidade de faixas, quando informada, deve ser maior que zero.");
            }

            TipoVia = tipoVia;
            Sentido = sentido;
            VelocidadeMaxima = velocidadeMaxima;
            QuantidadeFaixas = quantidadeFaixas;
        }
    }
}

