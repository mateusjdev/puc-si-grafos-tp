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
<!-- Descreva a representação: cruzamentos/interseções como Vértices e vias/ruas como Arestas, com ponderação dupla (distância em metros e tempo teórico em segundos). -->

### 2.2 Justificativa da Estrutura de Dados (Lista de Adjacência)
<!-- Fundamente o uso de Lista de Adjacência em vez de Matriz de Adjacência, utilizando a propriedade de planaridade de redes viárias (E = 3V - 6) e demonstrando que o grafo é esparso (E = O(V)). -->

### 2.3 Modelagem UML — Estrutura do Grafo
<!-- Insira o Diagrama de Classes UML das entidades core (Grafo, Vertice, Aresta e ListaDeAdjacencia) com atributos, métodos e visibilidade. -->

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

Quando o usuário interage com o mapa clicando em um ponto arbitrário, o par `(longitude, latitude)` capturado raramente coincide com as coordenadas exatas de uma interseção cadastrada na malha viária. Para converter uma coordenada geográfica qualquer em um vértice válido do grafo (*Snap to Nearest Node*), o sistema utiliza o componente `SpatialNearestNodeFinder` apoiado pelo `ChunkLoader`.

#### Estratégia de Carregamento Espacial (`ChunkLoader`)

Para evitar varreduras desnecessárias ou carregamento integral de áreas fora da região consultada, o `SpatialNearestNodeFinder` mantém uma referência privada ao `ChunkLoader`:

1. A requisição recebe um objeto `Coordenadas` contendo `longitude` e `latitude` (`double`).
2. Antes da busca, é invocado `ChunkLoader.EnsureLoaded(coordenada)` para garantir que o bloco (*chunk*) espacial correspondente àquela região geográfica esteja carregado em memória.
3. Em seguida, a busca percorre os vértices candidatos do(s) *chunk(s)* carregado(s), calculando a distância geodésica entre a coordenada de entrada $u = (\phi_1, \lambda_1)$ e cada vértice candidato $v = (\phi_2, \lambda_2)$.
4. Mantém-se o registro da menor distância encontrada e do vértice correspondente, retornando ao final o vértice mais próximo.

#### Cálculo de Distância via Fórmula de Haversine

Como a superfície terrestre é aproximadamente esférica, a distância física em metros entre dois pontos geográficos $(\phi_1, \lambda_1)$ e $(\phi_2, \lambda_2)$ (com latitudes $\phi$ e longitudes $\lambda$ convertidas para radianos) é obtida pela fórmula de Haversine:

$$
a = \sin^2\left(\frac{\Delta\phi}{2}\right) + \cos(\phi_1) \cdot \cos(\phi_2) \cdot \sin^2\left(\frac{\Delta\lambda}{2}\right)
$$

$$
c = 2 \cdot \mathrm{atan2}\left(\sqrt{a}, \sqrt{1 - a}\right)
$$

$$
d = R \cdot c
$$

Onde:

- $\Delta\phi = \phi_2 - \phi_1$ e $\Delta\lambda = \lambda_2 - \lambda_1$;
- $R = 6.371.000\text{ m}$ (raio médio da Terra);
- $d$ é a distância geodésica resultante em metros.

---

### 4.2 Arquitetura do Sistema

A arquitetura da aplicação segue o modelo cliente-servidor desacoplado via HTTP/JSON:

- **Backend (C# / ASP.NET Core Web API):**
  - Executa como uma aplicação console em C# hospedando uma API REST.
  - Responsável por manter os dados carregados sob demanda (`ChunkLoader`), executar a função de proximidade espacial (`SpatialNearestNodeFinder`) e acionar o motor de conectividade e roteamento para responder às requisições REST.
- **Frontend (Leaflet.js + HTML/CSS/JavaScript):**
  - Consome os endpoints da API via `fetch` assíncrono sobre HTTP/JSON.
  - Na inicialização, consulta `GET /obter-info-mapa` e utiliza o objeto `boundingBox` (`minLat`, `maxLat`, `minLong`, `maxLong`) para ajustar automaticamente o zoom e centralizar a câmera do mapa (`map.fitBounds()`) na área da cidade carregada.
  - Ao capturar cliques do usuário no mapa base (OpenStreetMap), pode consultar `GET /no-mais-proximo` para alinhar visualmente o marcador ao vértice viário mais próximo (*snap*).
  - Ao solicitar uma rota com 2 ou mais pontos, envia a lista ordenada de `Coordenadas[]` para `POST /calcular-rota`, renderizando o caminho retornado (`caminho`) como uma polilinha (`L.polyline`) e exibindo distância total, tempo estimado e métricas de execução.

```
+----------------------+       HTTP / JSON       +----------------------------------+
|   Frontend Web       | <=====================> |   Backend C# (API)               |
|   (Leaflet.js)       |                         |   RouteApiController             |
|                      |   GET /obter-info-mapa  |     |                            |
| - map.fitBounds()    |   GET /no-mais-proximo  |     +-> SpatialNearestNodeFinder |
| - Captura de cliques |   POST /calcular-rota   |     |     +-> ChunkLoader        |
| - L.polyline (rota)  |                         |     +-> Motor de Roteamento      |
+----------------------+                         +----------------------------------+
```

---

### 4.3 Contratos da API REST

Os contratos da API são especificados formalmente em TypeSpec (`docs/api/main.tsp`). Todos os dados trafegam em JSON (`application/json`), utilizando `double` para medidas/coordenadas e `long` para identificadores e contadores.

#### 1. `POST /calcular-rota`

Calcula a rota otimizada passando pela sequência de coordenadas fornecida (2 ou mais pontos).

- **Corpo da Requisição (`Coordenadas[]`):**

```json
[
  { "longitude": -43.9378, "latitude": -19.9208 },
  { "longitude": -43.9265, "latitude": -19.9321 }
]
```

- **Resposta `200 OK` (`RotaCalculada`):**

```json
{
  "sucesso": true,
  "conectado": true,
  "distanciaTotalMetros": 2450.75,
  "tempoTotalSegundos": 215.4,
  "caminho": [
    { "longitude": -43.9378, "latitude": -19.9208 },
    { "longitude": -43.9340, "latitude": -19.9250 },
    { "longitude": -43.9265, "latitude": -19.9321 }
  ],
  "metricas": {
    "tempoExecucaoMs": 12.84,
    "verticesVisitados": 1420,
    "arestasExploradas": 3180,
    "memoriaEstimadaKB": 512.5
  }
}
```

- **Resposta `400 Bad Request` (`RotaInvalida`):** retornado quando origem e destino pertencem a componentes desconectados da malha viária.

```json
{
  "sucesso": false,
  "conectado": false,
  "mensagem": "Origem e destino estão em componentes desconectados do mapa urbano."
}
```

#### 2. `GET /obter-info-mapa`

Retorna estatísticas gerais da malha carregada e os limites geográficos (*bounding box*) para enquadramento inicial do mapa no Leaflet.js.

- **Parâmetros:** nenhum.
- **Resposta `200 OK` (`InformacoesMapa`):**

```json
{
  "totalVertices": 48520,
  "totalArestas": 112340,
  "boundingBox": {
    "minLat": -20.0150,
    "maxLat": -19.8100,
    "minLong": -44.0450,
    "maxLong": -43.8600
  }
}
```

#### 3. `GET /no-mais-proximo`

Executa o *Snap to Nearest Node* para uma coordenada geográfica informada via *query string*, retornando o vértice mais próximo encontrado.

- **Parâmetros de Query (`Coordenadas`):** `longitude` (`double`) e `latitude` (`double`).
  - Exemplo: `GET /no-mais-proximo?longitude=-43.9378&latitude=-19.9208`
- **Resposta `200 OK` (`Vertice`):**

```json
{
  "id": 1048576,
  "coordenadas": {
    "longitude": -43.93775,
    "latitude": -19.92082
  }
}
```

---

### 4.4 Modelagem UML — API e DTOs

O diagrama de classes abaixo modela a camada de exposição HTTP (`RouteApiController`), o módulo de geoprocessamento (`SpatialNearestNodeFinder` e `ChunkLoader`) e os DTOs definidos no contrato TypeSpec (`docs/api/main.tsp`).

```mermaid
classDiagram
    class Controller {
        -SpatialNearestNodeFinder _nearestFinder
        +Calcular(coordenadas: Coordenadas[]) RotaCalculada | RotaInvalida
        +ObterInformacoesMapa() InformacoesMapa
        +NoMaisProximo(coordenadas: Coordenadas) Vertice
    }

    class SpatialNearestNodeFinder {
        -ChunkLoader _cl
        -double _menorDistancia
        +FindNearest(coordenada: Coordenadas) Vertice
        +CalcularDistanciaHaversine(u: Coordenadas, v: Coordenadas) double
    }

    class ChunkLoader {
        +EnsureLoaded(coordenada: Coordenadas) void
        +FindNearest(coordenada: Coordenadas) Vertice
    }

    class Coordenadas {
        +double longitude
        +double latitude
    }

    class RotaCalculada {
        +int statusCode
        +bool sucesso
        +bool conectado
        +double distanciaTotalMetros
        +double tempoTotalSegundos
        +Coordenadas[] caminho
        +Metricas metricas
    }

    class RotaInvalida {
        +int statusCode
        +bool sucesso
        +bool conectado
        +string mensagem
    }

    class InformacoesMapa {
        +int statusCode
        +long totalVertices
        +long totalArestas
        +BoundingBox boundingBox
    }

    class BoundingBox {
        +double minLat
        +double maxLat
        +double minLong
        +double maxLong
    }

    RouteApiController --> SpatialNearestNodeFinder : utiliza
    SpatialNearestNodeFinder *-- ChunkLoader : _cl
    SpatialNearestNodeFinder ..> Coordenadas : recebe
    SpatialNearestNodeFinder ..> Vertice : retorna
    ChunkLoader ..> Coordenadas : carrega região
    ChunkLoader ..> Vertice : consulta

    RouteApiController ..> Coordenadas : recebe
    RouteApiController ..> Vertice : retorna
    RouteApiController ..> RotaCalculada : retorna 200
    RouteApiController ..> RotaInvalida : retorna 400
    RouteApiController ..> InformacoesMapa : retorna 200

    Vertice *-- Coordenadas : coordenadas
    RotaCalculada *-- Coordenadas : caminho
    RotaCalculada *-- Metricas : metricas
    InformacoesMapa *-- BoundingBox : boundingBox
```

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
