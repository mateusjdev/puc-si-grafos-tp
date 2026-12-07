using Calculon.Algoritmos;
using Calculon.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CalculonTests.ExemplosUteis
{
    [TestClass()]
    public class RotaMinima
    {
        [TestMethod()]
        public void RotaMinima_01()
        {
            var grafo = new Grafo();

            var prefeitura_mg = new Vertice(0, -19.923648, -43.936256);
            var prefeitura_sp = new Vertice(1, -23.547500, -46.637500);
            var prefeitura_am = new Vertice(2, -3.1088897, -60.0510918); // Manaus
            var prefeitura_ap = new Vertice(3, 0.0384161, -51.0600990); // Macapá

            grafo.AdicionarVertice(prefeitura_mg);
            grafo.AdicionarVertice(prefeitura_sp);
            grafo.AdicionarVertice(prefeitura_am);
            grafo.AdicionarVertice(prefeitura_ap);

            var mg_sp = new Aresta(prefeitura_mg, prefeitura_sp, 50, 0, 0, "Comun", 1);
            var sp_mg = new Aresta(prefeitura_sp, prefeitura_mg, 500, 0, 0, "Comun", 1);

            var mg_am = new Aresta(prefeitura_mg, prefeitura_am, 50, 0, 0, "Comun", 1);
            var am_mg = new Aresta(prefeitura_am, prefeitura_mg, 170, 0, 0, "Comun", 1);

            var am_sp = new Aresta(prefeitura_am, prefeitura_sp, 280, 0, 0, "Comun", 1);
            var sp_am = new Aresta(prefeitura_sp, prefeitura_am, 1000, 0, 0, "Comun", 1);

            var sp_ap = new Aresta(prefeitura_sp, prefeitura_ap, 60, 0, 0, "Comun", 1);
            var ap_mg = new Aresta(prefeitura_ap, prefeitura_mg, 100, 0, 0, "Comun", 1);
            var ap_am = new Aresta(prefeitura_ap, prefeitura_am, 120, 0, 0, "Comun", 1);

            grafo.AdicionarAresta(mg_sp);
            grafo.AdicionarAresta(sp_mg);
            grafo.AdicionarAresta(mg_am);
            grafo.AdicionarAresta(am_mg);
            grafo.AdicionarAresta(am_sp);
            grafo.AdicionarAresta(sp_am);
            grafo.AdicionarAresta(sp_ap);
            grafo.AdicionarAresta(ap_mg);
            grafo.AdicionarAresta(ap_am);

            var rotaMinima = new VrpTspOptimizer(ETipoPeso.Distancia, [0, 1, 2], false);
            var resultado = rotaMinima.Executar(grafo, prefeitura_sp.Id) as ResultadoRota;
            Assert.IsNotNull(resultado);
            // 60 + 100 + 50
            Assert.AreEqual(resultado.CustoTotal, 210);
            Assert.AreEqual(string.Join(", ", resultado.Ordem), $"{prefeitura_sp.Id}, {prefeitura_mg.Id}, {prefeitura_am.Id}");
        }
    }
}
