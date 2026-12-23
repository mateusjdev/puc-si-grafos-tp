namespace Calculon.Parsing
{
    /// <summary>
    /// Gera identificadores inteiros determinísticos de 64 bits a partir de coordenadas geográficas
    /// quantizadas em 6 casas decimais (~11 cm de precisão), eliminando a necessidade de tabelas globais
    /// de deduplicação em memória.
    /// </summary>
    public static class IdentificadorVerticeCoordenada
    {
        public const int PrecisaoCasasDecimais = 6;
        private const double FatorEscala = 1_000_000.0;
        private const long OffsetLatitudeE6 = 90_000_000L;
        private const long OffsetLongitudeE6 = 180_000_000L;
        private const int ShiftLatitude = 29;

        /// <summary>
        /// Quantiza <paramref name="latitude"/> e <paramref name="longitude"/> em 6 casas decimais
        /// e empacota o par em um <see cref="long"/> positivo, determinístico e livre de colisões.
        /// </summary>
        public static long GerarId(double latitude, double longitude)
        {
            if (double.IsNaN(latitude) || double.IsInfinity(latitude) ||
                latitude < -90.0 || latitude > 90.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(latitude),
                    latitude,
                    "A latitude deve ser um número finito no intervalo [-90, 90].");
            }

            if (double.IsNaN(longitude) || double.IsInfinity(longitude) ||
                longitude < -180.0 || longitude > 180.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(longitude),
                    longitude,
                    "A longitude deve ser um número finito no intervalo [-180, 180].");
            }

            long latE6 = (long)Math.Round(latitude * FatorEscala, MidpointRounding.AwayFromZero);
            long lonE6 = (long)Math.Round(longitude * FatorEscala, MidpointRounding.AwayFromZero);

            long latOffset = latE6 + OffsetLatitudeE6;
            long lonOffset = lonE6 + OffsetLongitudeE6;

            return ((latOffset << ShiftLatitude) | lonOffset) + 1L;
        }

        /// <summary>
        /// Normaliza uma coordenada geográfica arredondando-a para 6 casas decimais
        /// e eliminando zero negativo (<c>-0.0</c>).
        /// </summary>
        public static double NormalizarCoordenada(double valor)
        {
            double arredondado = Math.Round(valor, PrecisaoCasasDecimais, MidpointRounding.AwayFromZero);
            return arredondado == 0.0 ? 0.0 : arredondado;
        }
    }
}
