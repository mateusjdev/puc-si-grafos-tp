# Etapa 1 — Modelagem e Planejamento da Solução

<!-- Identificação do grupo, tema escolhido (Tema 2: Otimização de Rotas Urbanas com Base em Mapas) e link do repositório Git -->

---

## 1. Descrição do Problema e Especificação dos Dados (Tarefa 1 — Member 1)

### 1.1 Contextualização do Problema
<!-- Descreva o contexto do Tema 2 (Otimização de Rotas Urbanas com Base em Mapas), o problema a ser resolvido e os objetivos da solução. -->

### 1.2 Dados de Entrada (OpenStreetMap / GeoJSON)
<!-- Especifique a origem da malha viária (OpenStreetMap/GeoJSON), área geográfica coberta e estrutura esperada dos arquivos de entrada. -->

### 1.3 Atributos Viários Processados
<!-- Detalhe como cada atributo será interpretado no processamento:
- oneway (sentido das vias)
- maxspeed (velocidade máxima)
- highway (tipo de via)
- lanes (quantidade de faixas)
-->

### 1.4 Modelagem UML — Parser (`GeoJsonParser`)
<!-- Insira o Diagrama de Classes UML do Parser (classe GeoJsonParser, dependências de leitura .geojson, conversores de geometria LineString para pontos/arestas e tratamento de exceções). -->

---

## 2. Modelagem Conceitual do Grafo e Justificativa (Tarefa 2 — Member 2)

### 2.1 Abstração Matemática do Mapa

Para solucionar o problema de otimização de rotas urbanas, a malha viária será representada por meio de um grafo direcionado e ponderado. Essa representação permite transformar os elementos geográficos do mapa em uma estrutura matemática, possibilitando a aplicação de algoritmos de busca e de caminho mínimo.

O grafo é definido formalmente como G = (V, E), em que V representa o conjunto de vértices e E representa o conjunto de arestas.

Os vértices representam os cruzamentos, as interseções e os pontos intermediários das vias. Cada vértice possui um identificador único e suas respectivas coordenadas geográficas, compostas pela latitude e longitude.

As arestas representam os trechos de ruas e avenidas que conectam os vértices. A utilização de um grafo direcionado permite representar os sentidos de circulação das vias, de modo que uma via de mão única seja representada por uma aresta direcionada, enquanto uma via de mão dupla seja representada por duas arestas com sentidos opostos.

Cada aresta possui uma ponderação dupla, composta pelos seguintes pesos:

- **Distância:** representa o comprimento do trecho da via, expresso em metros, calculado a partir das coordenadas geográficas.
- **Tempo:** representa o tempo teórico necessário para percorrer o trecho, expresso em segundos, calculado com base na distância e na velocidade máxima permitida na via.

O tempo teórico de deslocamento de uma aresta é calculado pela expressão:

$$
t(e) = \frac{3,6 \cdot d(e)}{v(e)}
$$

Em que:

- $t(e)$ representa o tempo de deslocamento em segundos;
- $d(e)$ representa a distância em metros;
- $v(e)$ representa a velocidade máxima da via em km/h, sendo $v(e) > 0$.

Além dos pesos, as arestas podem armazenar informações complementares, como a velocidade máxima permitida, o tipo da via e a quantidade de faixas, conforme a disponibilidade dessas informações na base de dados.

A ponderação dupla permite que os algoritmos de caminho mínimo sejam executados de acordo com dois critérios de otimização: menor distância ou menor tempo de deslocamento. A seleção do peso será realizada por meio de uma enumeração, permitindo a reutilização dos mesmos algoritmos para ambos os critérios.

A modelagem considera uma representação estática da malha viária, não contemplando inicialmente fatores dinâmicos, como congestionamentos, acidentes e condições climáticas. Dessa forma, o tempo de deslocamento calculado corresponde a uma estimativa teórica.

### 2.2 Justificativa da Modelagem

Para o armazenamento e a manipulação do grafo, optou-se pela utilização de uma lista de adjacência em vez de uma matriz de adjacência. Essa escolha se deve às características das redes viárias urbanas, nas quais cada vértice possui uma quantidade relativamente pequena de conexões em relação ao número total de vértices do grafo.

A matriz de adjacência possui complexidade espacial O(V²), pois necessita reservar espaço para todas as possíveis conexões entre os vértices, independentemente da existência de arestas. Por outro lado, a lista de adjacência possui complexidade espacial O(V + E), uma vez que armazena apenas os vértices e suas conexões existentes.

A escolha dessa estrutura pode ser fundamentada pela propriedade matemática de planaridade dos grafos. Um grafo é considerado planar quando pode ser representado em um plano sem que suas arestas se cruzem fora dos vértices. As redes viárias urbanas apresentam características próximas às de grafos planares, visto que grande parte das vias se conecta por meio de cruzamentos e interseções.

Para um grafo planar simples, não direcionado e com pelo menos três vértices, o número de arestas é limitado pela expressão:

E ≤ 3V − 6

Essa propriedade demonstra que o número de arestas cresce, no máximo, linearmente em relação ao número de vértices, ou seja, E = O(V).

Essa relação pode ser demonstrada a partir da fórmula de Euler para grafos planares conexos:

$$
V - E + F = 2
$$

Em que $F$ representa a quantidade de faces do grafo, incluindo a face externa.

Considerando um grafo planar simples e conexo, com pelo menos três vértices, cada face possui uma fronteira de comprimento mínimo igual a três. Como cada aresta é contabilizada duas vezes nas fronteiras das faces, temos:

$$
3F \leq 2E
$$

Isolando $F$ na fórmula de Euler e substituindo na desigualdade:

$$
3(2 - V + E) \leq 2E
$$

$$
6 - 3V + 3E \leq 2E
$$

$$
E \leq 3V - 6
$$

Portanto:

$$
E = O(V)
$$

Embora a malha viária real não seja necessariamente planar, devido à existência de viadutos, túneis e outras estruturas, suas características de conectividade favorecem a representação por meio de grafos esparsos.

Considerando um grafo simples subjacente planar, no qual cada conexão pode originar até duas arestas direcionadas, a representação de vias de mão dupla aumenta a quantidade de arestas por um fator constante, preservando seu crescimento linear.

Dessa forma, sob essas hipóteses, a complexidade espacial da lista de adjacência pode ser simplificada de O(V + E) para O(V). O armazenamento de dois pesos por aresta não altera essa complexidade assintótica, pois a quantidade de informações armazenadas por aresta é constante.

Outro benefício da lista de adjacência é a eficiência na consulta aos vértices vizinhos, pois permite percorrer somente as arestas existentes que partem de determinado vértice, sem a necessidade de verificar todas as possíveis conexões do grafo.

Portanto, a utilização da lista de adjacência proporciona maior eficiência no armazenamento da malha viária e no processamento de suas conexões, tornando-se uma estrutura adequada para a aplicação dos algoritmos de busca e de caminho mínimo em redes urbanas de grande escala.

### 2.3 Modelagem UML das Entidades

A estrutura do grafo foi modelada utilizando os princípios da programação orientada a objetos, buscando separar as responsabilidades de representação, armazenamento e manipulação dos elementos da malha viária.

A modelagem é composta pelas classes Grafo, Vertice, Aresta e ListaDeAdjacencia, além da enumeração TipoPeso.

A classe Grafo é responsável pelo gerenciamento dos vértices e das arestas, disponibilizando métodos de inserção e consulta que serão utilizados pelos demais componentes do sistema. Os vértices serão armazenados em um dicionário que associa seus identificadores aos respectivos objetos.

A classe Vertice representa um ponto geográfico da malha viária, armazenando seu identificador único e suas coordenadas de latitude e longitude.

A classe Aresta representa um trecho direcionado de uma via, contendo referências aos vértices de origem e destino, os pesos de distância e tempo e as informações complementares da via. Essa classe disponibiliza o método GetPeso, responsável por retornar o peso correspondente ao critério de otimização selecionado por meio da enumeração TipoPeso.

A classe ListaDeAdjacencia é responsável pelo armazenamento das conexões do grafo, utilizando um dicionário que associa o identificador de cada vértice a uma lista de suas arestas de saída. Essa organização permite consultar diretamente as conexões existentes de determinado vértice.

A enumeração TipoPeso define os dois critérios de otimização disponíveis no sistema: distância e tempo. Sua utilização permite que os algoritmos de caminho mínimo sejam executados com diferentes pesos sem a necessidade de alterar suas implementações.

Quanto aos relacionamentos, a classe Grafo possui uma relação de composição com as classes Vertice e ListaDeAdjacencia. A classe ListaDeAdjacencia, por sua vez, possui uma relação de composição com a classe Aresta. Cada aresta estabelece duas associações com a classe Vertice, representando sua origem e seu destino.

A separação dessas responsabilidades favorece a organização, a manutenção e a reutilização do código, permitindo que os algoritmos utilizem a estrutura do grafo sem depender diretamente dos detalhes de armazenamento.

![Diagrama de classes UML](./images/uml.png)

*Figura 1 — Diagrama de classes da estrutura do grafo.*

Fonte: elaboração própria.

---

## 3. Especificação Teórica dos Algoritmos (Tarefa 3 — Member 3)

### 3.1 Caminho Mínimo: Dijkstra e Bellman-Ford
<!-- Apresente a descrição formal, complexidade e pseudocódigo do algoritmo de Dijkstra (principal) e do Bellman-Ford (comparativo de performance). -->

### 3.2 Verificação de Conectividade (BFS / DFS)
<!-- Descreva a verificação prévia de conectividade por BFS/DFS para validar se origem e destino pertencem ao mesmo componente conexo. -->

### 3.3 Rotas com Múltiplos POIs (TSP / VRP)
<!-- Formule a estratégia para rotas com mais de 2 pontos de interesse utilizando a heurística do Vizinho Mais Próximo (Nearest Neighbor) sobre os menores caminhos calculados. -->

### 3.4 Modelagem UML — Motor de Algoritmos
<!-- Insira o Diagrama de Classes UML com as classes e interfaces: DijkstraSolver, BellmanFordSolver, BfsDfsConectividade e VrpTspOptimizer. -->

---

## 4. Geoprocessamento, Arquitetura de Comunicação e API (Tarefa 4 — Member 4)

### 4.1 Função Espacial de Proximidade (*Snap to Nearest Node*)
<!-- Especifique o cálculo via fórmula de Haversine para converter cliques no mapa (latitude/longitude) em vértices válidos do grafo. -->

### 4.2 Arquitetura do Sistema
<!-- Descreva a integração entre o backend em C# (servidor Kestrel / Minimal API) e o frontend em Leaflet.js. -->

### 4.3 Contratos da API REST
<!-- Especifique os endpoints (ex: GET /api/rota), parâmetros de entrada e estrutura de resposta em JSON. -->

### 4.4 Modelagem UML — API e DTOs
<!-- Insira o Diagrama de Classes UML para SpatialNearestNodeFinder, RouteApiController, RouteRequestDTO, RouteResultDTO e MetricsDTO. -->

---

## 5. Plano de Desenvolvimento, Métricas e Fluxo End-to-End (Tarefa 5 — Member 5)

### 5.1 Cronograma e Fases de Desenvolvimento
<!-- Detalhe o cronograma dividido nas fases de implementação, integração, testes e escrita do artigo final SBC. -->

### 5.2 Metodologia de Medição e Benchmarking
<!-- Especifique a coleta de tempo (Stopwatch), contagem de vértices explorados e estimativa de consumo de memória. -->

### 5.3 Matriz de Responsabilidades e Versionamento (Git)
<!-- Defina a matriz de responsabilidades dos integrantes e a estratégia de branches/commits no Git. -->

### 5.4 Modelagem UML — Diagrama de Sequência (Fluxo End-to-End)
<!-- Insira o Diagrama de Sequência UML completo: interação no Leaflet.js -> RouteApiController -> SpatialNearestNodeFinder -> BFS/DFS -> Dijkstra -> retorno e renderização da rota. -->

---

## 6. Diagrama de Classes Geral do Sistema (Unificado)

<!-- Insira o Diagrama de Classes Geral unificando todas as classes das Tarefas 1 a 5 (Leaflet.js Frontend, RouteApiController, GeoJsonParser, SpatialNearestNodeFinder, Grafo, ListaDeAdjacencia, Vertice, Aresta, BfsDfsConectividade, DijkstraSolver, BellmanFordSolver, VrpTspOptimizer, RouteResultDTO, MetricsDTO). -->
