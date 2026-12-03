namespace Calculon.Core
{
    public class Aresta
    {
        public Vertice Origem { get; private set; }
        public Vertice Destino { get; private set; }
        public double Distancia { get; private set; }
        public double Tempo { get; private set; }
        public double VelocidadeMaxima { get; private set; }
        public string TipoVia { get; private set; }
        public int? QuantidadeFaixas { get; private set; }

        public Aresta(
            Vertice origem,
            Vertice destino,
            double distancia,
            double tempo,
            double velocidadeMaxima,
            string tipoVia,
            int? quantidadeFaixas)
        {
            Origem = origem;
            Destino = destino;
            Distancia = distancia;
            Tempo = tempo;
            VelocidadeMaxima = velocidadeMaxima;
            TipoVia = tipoVia;
            QuantidadeFaixas = quantidadeFaixas;
        }

        public double GetPeso(ETipoPeso tipo)
        {
            double peso = Distancia;

            if (tipo == ETipoPeso.Tempo)
            {
                peso = Tempo;
            }

            return peso;
        }
    }
}
