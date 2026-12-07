namespace Calculon.Geoprocessamento
{
    /// <summary>
    /// Funções auxiliares de geoprocessamento para cálculo de distâncias na superfície terrestre.
    /// </summary>
    public static class CalculoGeodesico
    {
        /// <summary>
        /// Raio médio da Terra em metros utilizado na fórmula de Haversine.
        /// </summary>
        public const double RaioTerraMetros = 6_371_000.0;

        /// <summary>
        /// Calcula a distância geodésica em metros entre dois pares de coordenadas
        /// utilizando a fórmula de Haversine.
        /// </summary>
        public static double CalcularDistanciaHaversineMetros(
            double latitude1,
            double longitude1,
            double latitude2,
            double longitude2)
        {
            double dLat = ParaRadianos(latitude2 - latitude1);
            double dLon = ParaRadianos(longitude2 - longitude1);
            double lat1Rad = ParaRadianos(latitude1);
            double lat2Rad = ParaRadianos(latitude2);

            double sinLat = Math.Sin(dLat / 2.0);
            double sinLon = Math.Sin(dLon / 2.0);

            double a = (sinLat * sinLat) +
                       (Math.Cos(lat1Rad) * Math.Cos(lat2Rad) * sinLon * sinLon);

            double c = 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1.0 - a));
            return RaioTerraMetros * c;
        }

        private static double ParaRadianos(double graus) => graus * (Math.PI / 180.0);
    }
}
