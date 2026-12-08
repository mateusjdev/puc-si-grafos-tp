# 📋 Etapa 2: MVP

## Divisão da Etapa 2 em 5 Tarefas de Implementação do MVP

### 1. Integrante 1 — Ingestão, Parsing e Transformação do Mapa

Foco: leitura da malha viária real do OpenStreetMap (GeoJSON RFC 7946), tratamento de tags heterogêneas e deduplicação geométrica de interseções.

* **`GeoJsonParser`:** Leitura e desserialização do arquivo `.geojson` (extração das *Features* e geometrias `LineString`).

* **`ConversorAtributos`:** Interpretação das tags viárias (`oneway`, `maxspeed`, `highway`, `lanes`) para definir direcionamento (mão única vs. mão dupla) e velocidade padrão quando ausente.

* **`TransformacaoDados`:** Conversão dos dados brutos do GeoJSON em objetos `Vertice` e `Aresta`, cálculo inicial dos pesos (distância física e tempo teórico) e tratamento de exceções/inconsistências de parsing.

* **Classes e tipos faltantes da modelagem (Tarefa 1):**

  * **`GeoJsonFileReader`, `GeoJsonFeatureCollection`, `GeoJsonFeature` e `GeoJsonGeometry`:** Leitura e desserialização estruturada via `System.Text.Json`.

  * **`ConversorGeometria`:** Validação de `LineString`, cálculo da distância de Haversine e cálculo do tempo teórico de percurso.

  * **`AtributosVia` e `SentidoVia`:** Encapsulamento das propriedades da via e enumeração de direcionamento (`MaoDupla`, `MaoUnicaDireta`, `MaoUnicaReversa`).

  * **Hierarquia de Exceções:** `GeoJsonParseException`, `ArquivoGeoJsonNaoEncontradoException`, `FormatoGeoJsonInvalidoException`, `GeometriaInvalidaException` e `AtributoViarioInvalidoException`.

### 2. Integrante 2 — Núcleo da Estrutura do Grafo

Foco: representação matemática ($G = (V, E)$) em memória sem bibliotecas externas, fornecendo a base estrutural sobre a qual todos os algoritmos operam.

* **`Vertice`:** Entidade do cruzamento/interseção contendo `Id` e coordenadas (`Latitude`, `Longitude`).

* **`Aresta`:** Entidade do trecho direcionado da via com referência a origem/destino, ponderação dupla (`Distancia`, `Tempo`), atributos complementares (`maxspeed`, `highway`, `lanes`) e método `GetPeso(TipoPeso)`.

* **`ListaDeAdjacencia` (`ListaAdjacencia`):** Dicionário que associa cada vértice à lista de suas arestas de saída, garantindo eficiência espacial ($O(V + E)$).

* **`Grafo` / `GrafoEngine`:** Gerenciador central dos vértices e da lista de adjacência, com métodos de inserção e consulta de vizinhos.

* **Classes e tipos faltantes da modelagem (Tarefas 2 e 3):**

  * **`TipoPeso` (Enum):** Define os critérios de otimização (distância em metros e tempo teórico em segundos) para reutilização no método `GetPeso` e nos algoritmos.

  * **`POI`:** Especialização de `Vertice` com coordenadas, `nome` e `demanda` para cenários de roteamento com múltiplos pontos.

### 3. Integrante 3 — Motor de Caminho Mínimo e Otimização Multi-Ponto (TSP/VRP)

Foco: algoritmos principais de roteamento, orquestração pelo padrão *Strategy* e heurísticas para múltiplos pontos de interesse.

* **`DijkstraSolver` (`Dijkstra`):** Implementação do algoritmo de **Dijkstra** com fila de prioridade (Min-Heap) para pesos não negativos.

* **`VrpTspOptimizer` (`VizinhoMaisProximo` / `RoteadorVRP`):** Construção da matriz de distâncias entre múltiplos POIs (utilizando o Dijkstra) e aplicação da heurística do Vizinho Mais Próximo (TSP) e agrupamento (VRP).

* **Classes e interfaces faltantes da modelagem (Tarefa 3):**

  * **`Algoritmo` (Interface) e `MotorDeAlgoritmos`:** Orquestrador no padrão *Strategy* que seleciona e executa os algoritmos (`executar(g, s)`) e monta a matriz de distâncias entre POIs.

  * **`Resultado` (Abstrata), `ResultadoCaminhoMinimo` e `ResultadoRota`:** Estruturas para armazenar `dist[]`, `pred[]`, reconstrução do caminho (`caminhoAte(v)`), sequência de rotas/POIs e `custoTotal`.

### 4. Integrante 4 — Conectividade, Geoprocessamento e API REST

Foco: travessias clássicas em grafo, carregamento espacial sob demanda e exposição dos contratos HTTP/JSON para o frontend.

* **`BfsDfsConectividade` (`BFS` e `DFS`):** Implementação de **BFS** (fila) e **DFS** (pilha/recursão) para validar se origem e destino estão no mesmo componente conexo antes de executar o cálculo de caminho mínimo.

* **`Controller` (`RouteApiController`):** Endpoints da API (`POST /calcular-rota`, `GET /obter-info-mapa`, `GET /no-mais-proximo`).

* **Classes e DTOs faltantes da modelagem (Tarefas 3 e 4):**

  * **`ResultadoConectividade`:** Retorno das buscas de conectividade (`visitado[]`, `numComponentes`, `ehConexo()`).

  * **`SpatialNearestNodeFinder` e `ChunkLoader`:** Serviço de *Snap to Nearest Node* com cálculo geodésico via fórmula de **Haversine** e carregamento espacial sob demanda (`EnsureLoaded`) por *chunks*.

  * **DTOs da API:** `Coordenadas`, `RotaCalculada`, `RotaInvalida`, `InformacoesMapa` e `BoundingBox`.

### 5. Integrante 5 — Algoritmo Comparativo, Indexação Espacial e Métricas

Foco: benchmarking de desempenho, aceleração espacial 2D do zero e instrumentação experimental.

* **`BellmanSolver` (`BellmanFord` / `BellmanFordSolver`):** Implementação do algoritmo de **Bellman-Ford** ($O(V \cdot E)$) com parada antecipada e detecção de ciclo negativo para comparação de performance com o Dijkstra.

* **`KdTree`:** Implementação de árvore binária espacial 2D (Latitude/Longitude) para acelerar a busca do vértice mais próximo no *Snap to Nearest Node* em $O(\log V)$, integrando ao `SpatialNearestNodeFinder`.

* **`Metricas`:** DTO/estrutura de armazenamento dos indicadores de desempenho coletados durante a execução dos algoritmos.

* **Classes faltantes da modelagem (Tarefas 3, 4 e 5):**

  * **`KdNode`:** Nó da árvore binária espacial 2D (`KdTree`) particionado alternadamente por latitude e longitude.

  * **`MetricasProfiler`:** Instrumentação para capturar `tempoExecucaoMs` (via `System.Diagnostics.Stopwatch`), contadores `verticesVisitados`, `arestasExploradas`, `relaxamentosBemSucedidos` e estimativa de memória via `GC.GetAllocatedBytesForCurrentThread()`.

### Resumo da Distribuição (Visão Rápida)

| Integrante | Classes Principais | Adicionados |
| ----- | ----- | ----- |
| **Integrante 1** | `GeoJsonParser`, `ConversorAtributos`, `TransformacaoDados` | `GeoJsonFileReader`, `GeoJsonFeatureCollection`, `GeoJsonFeature`, `GeoJsonGeometry`, `ConversorGeometria`, `AtributosVia`, `SentidoVia`, `GeoJsonParseException` (e subclasses) |
| **Integrante 2** | `Grafo` / `GrafoEngine`, `Vertice`, `Aresta`, `ListaDeAdjacencia` (`ListaAdjacencia`) | `TipoPeso`, `POI` |
| **Integrante 3** | `DijkstraSolver` (`Dijkstra`), `VrpTspOptimizer` (`VizinhoMaisProximo`, `RoteadorVRP`) | `Algoritmo`, `MotorDeAlgoritmos`, `Resultado`, `ResultadoCaminhoMinimo`, `ResultadoRota` |
| **Integrante 4** | `BfsDfsConectividade` (`BFS`, `DFS`), `Controller` (`RouteApiController`) | `ResultadoConectividade`, `SpatialNearestNodeFinder`, `ChunkLoader`, DTOs (`Coordenadas`, `RotaCalculada`, `RotaInvalida`, `InformacoesMapa`, `BoundingBox`) |
| **Integrante 5** | `BellmanSolver` (`BellmanFord`), `KdTree`, `Metricas` | `KdNode`, `MetricasProfiler` |
