namespace Calculon.Core
{
    public class Vertice
    {
        public long Id { get; private set; }
        public double Latitude { get; private set; }
        public double Longitude { get; private set; }

        public Vertice(long id, double latitude, double longitude)
        {
            Id = id;
            Latitude = latitude;
            Longitude = longitude;
        }
    }
}
