using Calculon.Core;

namespace Calculon.Geoprocessamento
{
    /// <summary>
    /// Nó da árvore KD, particionado alternadamente por latitude e longitude.
    /// </summary>
    public sealed class KdNode
    {
        internal KdNode(
            Vertice vertice,
            int ordem,
            bool divideLatitude,
            KdNode? esquerda,
            KdNode? direita)
        {
            Vertice = vertice;
            Ordem = ordem;
            DivideLatitude = divideLatitude;
            Esquerda = esquerda;
            Direita = direita;

            MinLatitude = MaxLatitude = vertice.Latitude;
            MinLongitude = MaxLongitude = vertice.Longitude;

            IncluirLimites(esquerda);
            IncluirLimites(direita);
        }

        internal Vertice Vertice { get; }
        internal int Ordem { get; }
        internal bool DivideLatitude { get; }
        internal KdNode? Esquerda { get; }
        internal KdNode? Direita { get; }
        internal double MinLatitude { get; private set; }
        internal double MaxLatitude { get; private set; }
        internal double MinLongitude { get; private set; }
        internal double MaxLongitude { get; private set; }

        private void IncluirLimites(KdNode? no)
        {
            if (no is null)
            {
                return;
            }

            MinLatitude = Math.Min(MinLatitude, no.MinLatitude);
            MaxLatitude = Math.Max(MaxLatitude, no.MaxLatitude);
            MinLongitude = Math.Min(MinLongitude, no.MinLongitude);
            MaxLongitude = Math.Max(MaxLongitude, no.MaxLongitude);
        }
    }
}
