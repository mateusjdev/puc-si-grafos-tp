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
        public int QuantidadeFaixas { get; private set; }

        // Não foi excluido porque outras branches dependem desse código.
        [Obsolete("O tempo é uma relação de velocidade e distancia.")]
        public Aresta(
            Vertice origem,
            Vertice destino,
            double distancia,
            double tempo,
            double velocidadeMaxima,
            string tipoVia,
            int quantidadeFaixas = -1)
        {
            Origem = origem;
            Destino = destino;
            Distancia = distancia;
            Tempo = Distancia / VelocidadeMaxima;
            VelocidadeMaxima = velocidadeMaxima;
            TipoVia = tipoVia;
            QuantidadeFaixas = quantidadeFaixas;
        }

        public Aresta(
            Vertice origem,
            Vertice destino,
            double distancia,
            double velocidadeMaxima,
            string tipoVia,
            int quantidadeFaixas = -1)
        {
            Origem = origem;
            Destino = destino;
            Distancia = distancia;
            Tempo = Distancia / VelocidadeMaxima;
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
