using Calculon.Core;

namespace Calculon.Geoprocessamento
{
    /// <summary>
    /// Índice espacial bidimensional para busca exata do vértice mais próximo.
    /// </summary>
    public sealed class KdTree
    {
        private readonly KdNode? _raiz;

        public KdTree(IReadOnlyList<Vertice> vertices)
        {
            ArgumentNullException.ThrowIfNull(vertices);

            var itens = new ItemVertice[vertices.Count];
            for (int i = 0; i < vertices.Count; i++)
            {
                itens[i] = new ItemVertice(vertices[i], i);
            }

            _raiz = Construir(itens, 0, itens.Length, divideLatitude: true);
        }

        public Vertice? FindNearest(Coordenadas coordenada)
        {
            ArgumentNullException.ThrowIfNull(coordenada);

            Vertice? maisProximo = null;
            int ordemMaisProxima = int.MaxValue;
            double menorDistancia = double.PositiveInfinity;
            Buscar(_raiz, coordenada, ref maisProximo, ref ordemMaisProxima, ref menorDistancia);
            return maisProximo;
        }

        private static KdNode? Construir(ItemVertice[] itens, int inicio, int fim, bool divideLatitude)
        {
            if (inicio >= fim)
            {
                return null;
            }

            Array.Sort(
                itens,
                inicio,
                fim - inicio,
                divideLatitude
                    ? Comparer<ItemVertice>.Create((a, b) => Comparar(a.Vertice.Latitude, b.Vertice.Latitude, a.Ordem, b.Ordem))
                    : Comparer<ItemVertice>.Create((a, b) => Comparar(a.Vertice.Longitude, b.Vertice.Longitude, a.Ordem, b.Ordem)));

            int meio = inicio + ((fim - inicio) / 2);
            ItemVertice item = itens[meio];

            KdNode? esquerda = Construir(itens, inicio, meio, !divideLatitude);
            KdNode? direita = Construir(itens, meio + 1, fim, !divideLatitude);
            return new KdNode(item.Vertice, item.Ordem, divideLatitude, esquerda, direita);
        }

        private static void Buscar(
            KdNode? no,
            Coordenadas coordenada,
            ref Vertice? maisProximo,
            ref int ordemMaisProxima,
            ref double menorDistancia)
        {
            if (no is null || DistanciaMinimaARegiao(no, coordenada) > menorDistancia + 0.000001)
            {
                return;
            }

            double distancia = CalculoGeodesico.CalcularDistanciaHaversineMetros(
                coordenada.Latitude,
                coordenada.Longitude,
                no.Vertice.Latitude,
                no.Vertice.Longitude);

            if (distancia < menorDistancia ||
                (distancia == menorDistancia && no.Ordem < ordemMaisProxima))
            {
                menorDistancia = distancia;
                maisProximo = no.Vertice;
                ordemMaisProxima = no.Ordem;
            }

            KdNode? primeiro;
            KdNode? segundo;
            double valorConsulta = no.DivideLatitude ? coordenada.Latitude : coordenada.Longitude;
            double valorNo = no.DivideLatitude ? no.Vertice.Latitude : no.Vertice.Longitude;

            if (valorConsulta < valorNo)
            {
                primeiro = no.Esquerda;
                segundo = no.Direita;
            }
            else
            {
                primeiro = no.Direita;
                segundo = no.Esquerda;
            }

            Buscar(primeiro, coordenada, ref maisProximo, ref ordemMaisProxima, ref menorDistancia);
            Buscar(segundo, coordenada, ref maisProximo, ref ordemMaisProxima, ref menorDistancia);
        }

        private static double DistanciaMinimaARegiao(KdNode no, Coordenadas coordenada)
        {
            double latitudeConsulta = ParaRadianos(coordenada.Latitude);
            double longitudeConsulta = ParaRadianos(coordenada.Longitude);
            double minLatitude = ParaRadianos(no.MinLatitude);
            double maxLatitude = ParaRadianos(no.MaxLatitude);
            double minLongitude = ParaRadianos(no.MinLongitude);
            double maxLongitude = ParaRadianos(no.MaxLongitude);

            double maiorCossenoLongitude = MaiorCossenoNoIntervalo(
                longitudeConsulta,
                minLongitude,
                maxLongitude);

            double coeficienteSeno = Math.Sin(latitudeConsulta);
            double coeficienteCosseno = Math.Cos(latitudeConsulta) * maiorCossenoLongitude;
            double maiorProdutoEscalar = Math.Max(
                ProdutoEscalar(coeficienteSeno, coeficienteCosseno, minLatitude),
                ProdutoEscalar(coeficienteSeno, coeficienteCosseno, maxLatitude));

            double latitudeOtima = Math.Atan2(coeficienteSeno, coeficienteCosseno);
            if (latitudeOtima >= minLatitude && latitudeOtima <= maxLatitude)
            {
                maiorProdutoEscalar = Math.Max(
                    maiorProdutoEscalar,
                    ProdutoEscalar(coeficienteSeno, coeficienteCosseno, latitudeOtima));
            }

            maiorProdutoEscalar = Math.Clamp(maiorProdutoEscalar, -1.0, 1.0);
            return CalculoGeodesico.RaioTerraMetros * Math.Acos(maiorProdutoEscalar);
        }

        private static double MaiorCossenoNoIntervalo(double longitudeConsulta, double minLongitude, double maxLongitude)
        {
            if (maxLongitude - minLongitude >= 2.0 * Math.PI)
            {
                return 1.0;
            }

            double menorVolta = Math.Ceiling((minLongitude - longitudeConsulta) / (2.0 * Math.PI));
            double maiorVolta = Math.Floor((maxLongitude - longitudeConsulta) / (2.0 * Math.PI));
            if (menorVolta <= maiorVolta)
            {
                return 1.0;
            }

            return Math.Max(
                Math.Cos(longitudeConsulta - minLongitude),
                Math.Cos(longitudeConsulta - maxLongitude));
        }

        private static double ProdutoEscalar(double coeficienteSeno, double coeficienteCosseno, double latitude)
        {
            return (coeficienteSeno * Math.Sin(latitude)) +
                   (coeficienteCosseno * Math.Cos(latitude));
        }

        private static int Comparar(double a, double b, int ordemA, int ordemB)
        {
            int comparacao = a.CompareTo(b);
            return comparacao != 0 ? comparacao : ordemA.CompareTo(ordemB);
        }

        private static double ParaRadianos(double graus) => graus * (Math.PI / 180.0);

        private readonly record struct ItemVertice(Vertice Vertice, int Ordem);
    }
}
