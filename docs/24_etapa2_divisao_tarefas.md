# 📋 Etapa 2: MPV

## Divisão da Etapa 2 em 5 Tarefas de Implementação do MPV

### 1. Integrante 1 — Ingestão, Parsing e Transformação do Mapa

Pendente
<!--
Foco: leitura da malha viária real e conversão em elementos do grafo.

* **`GeoJsonParser`:** Leitura e desserialização do arquivo `.geojson` (extração das *Features* e geometrias `LineString`).
* **`ConversorAtributos`:** Interpretação das tags viárias (`oneway`, `maxspeed`, `highway`, `lanes`) para definir direcionamento (mão única vs. mão dupla) e velocidade padrão quando ausente.
* **`TransformacaoDados`:** Conversão dos dados brutos do GeoJSON em objetos `Vertice` e `Aresta`, cálculo inicial dos pesos (distância física e tempo teórico) e tratamento de exceções/inconsistências de parsing.
* **Complexidade:** **Média-Alta** — exige manipulação de grandes volumes de dados geográficos e tratamento de casos de borda do OpenStreetMap.
-->

### 2. Integrante 2 — Núcleo da Estrutura do Grafo

Foco: representação matemática ($G = (V, E)$) sem bibliotecas externas.

* **`Vertice`:** Entidade do cruzamento/interseção contendo `Id` e coordenadas (`Latitude`, `Longitude`).
* **`Aresta`:** Entidade do trecho direcionado da via com referência a origem/destino, ponderação dupla (`Distancia`, `Tempo`), atributos complementares (`maxspeed`, `highway`, `lanes`) e método `GetPeso(TipoPeso)`.
* **`ListaDeAdjacencia`:** Dicionário que associa cada vértice à lista de suas arestas de saída, garantindo eficiência espacial ($O(V + E)$).
* **`Grafo` / `GrafoEngine`:** Gerenciador central dos vértices e da lista de adjacência, com métodos de inserção e consulta de vizinhos.
* **Classes/Tipos faltantes da modelagem:**
  * **`TipoPeso` (Enum):** Define os critérios de otimização (`Distancia`, `Tempo`) para reutilização pelos algoritmos.
  * **`POI`:** Especialização de `Vertice` com atributos de ponto de interesse (como `nome` e `demanda` para cenários de roteamento).
* **Complexidade:** **Média-Alta** — é a base da qual todos os outros módulos dependem.

### 3. Integrante 3 — Motor de Caminho Mínimo e Multi-Ponto (TSP/VRP)

Foco: algoritmos principais de roteamento e padrão Strategy.

* **`DijkstraSolver`:** Implementação do algoritmo de **Dijkstra** com fila de prioridade (Min-Heap) para pesos não negativos.
* **`VrpTspOptimizer` (`VizinhoMaisProximo` / `RoteadorVRP`):** Construção da matriz de distâncias entre múltiplos POIs (usando o Dijkstra) e aplicação da heurística do Vizinho Mais Próximo (TSP) / agrupamento (VRP).
* **Classes/Interfaces faltantes da modelagem:**
  * **`Algoritmo` (Interface) e `MotorDeAlgoritmos`:** Orquestrador no padrão *Strategy* que seleciona e executa os algoritmos (`executar(g, s)`) e monta a matriz de distâncias.
  * **`Resultado` (Abstrata), `ResultadoCaminhoMinimo` e `ResultadoRota`:** Estruturas para armazenar `dist[]`, `pred[]`, reconstrução do caminho (`caminhoAte(v)`), sequência de POIs e custo total.
* **Complexidade:** **Alta** — envolve o algoritmo central do MVP, reconstrução de caminhos e heurística para problema NP-difícil.

### 4. Integrante 4 — Conectividade, Geoprocessamento e API REST

Foco: travessias em grafo, carregamento espacial e exposição HTTP/JSON.

* **`BfsDfsConectividade`:** Implementação de **BFS** (fila) e **DFS** (pilha/recursão) para validar se origem e destino estão no mesmo componente conexo antes de rodar o caminho mínimo.
* **`Controller` (`RouteApiController`):** Endpoints da API (`POST /calcular-rota`, `GET /obter-info-mapa`, `GET /no-mais-proximo`).
* **Classes faltantes da modelagem:**
  * **`ResultadoConectividade`:** Retorno das buscas de conectividade (`visitado[]`, `numComponentes`, `ehConexo()`).
  * **`SpatialNearestNodeFinder` e `ChunkLoader`:** Serviço de *Snap to Nearest Node* com cálculo geodésico via fórmula de **Haversine** e carregamento sob demanda por *chunks* espaciais.
  * **DTOs da API:** `Coordenadas`, `RotaCalculada`, `RotaInvalida`, `InformacoesMapa` e `BoundingBox`.
* **Complexidade:** **Alta** — combina algoritmos clássicos de travessia em grafo com a camada espacial e de integração com o frontend.

### 5. Integrante 5 — Algoritmo Comparativo, Indexação Espacial e Métricas

Pendente

<!-- 
Foco: benchmarking de desempenho e aceleração espacial.

* **`BellmanSolver` (`BellmanFord`):** Implementação do algoritmo de **Bellman-Ford** (\\(O(V \cdot E)\\)) com parada antecipada e detecção de ciclo negativo para comparação de performance com o Dijkstra.
* **`KdTree` (e `KdNode`):** Implementação de árvore binária espacial 2D (Latitude/Longitude) para acelerar a busca do vértice mais próximo no *Snap to Nearest Node* em \\(O(\log V)\\), integrando ao `SpatialNearestNodeFinder`.
* **`Metricas` (`MetricasProfiler` + DTO `Metricas`):** Instrumentação para capturar `tempoExecucaoMs` (via `Stopwatch`), `verticesVisitados`, `arestasExploradas` e `memoriaEstimadaKB`.
* **Complexidade:** **Alta** — exige implementação do Bellman-Ford, uma árvore espacial do zero e instrumentação de profiling para os experimentos do relatório.
-->

### Resumo da Distribuição (Visão Rápida)

| Integrante | Classes Principais | Faltantes Adicionadas |
| :--- | :--- | :--- |
| **Integrante 2** | `Grafo`/`GrafoEngine`, `Vertice`, `Aresta`, `ListaDeAdjacencia` | `TipoPeso`, `POI` |
| **Integrante 3** | `DijkstraSolver`, `VrpTspOptimizer` | `Algoritmo`, `MotorDeAlgoritmos`, `Resultado`, `ResultadoCaminhoMinimo`, `ResultadoRota` |
| **Integrante 4** | `BfsDfsConectividade`, `Controller` | `ResultadoConectividade`, `SpatialNearestNodeFinder`, `ChunkLoader`, DTOs (`Coordenadas`, `RotaCalculada`, `RotaInvalida`, `InformacoesMapa`, `BoundingBox`) |

<!--
| **Integrante 1** | `GeoJsonParser`, `ConversorAtributos`, `TransformacaoDados` | — |
| **Integrante 5** | `BellmanSolver`, `KdTree`, `Metricas` | `KdNode`, `MetricasProfiler` |
-->
