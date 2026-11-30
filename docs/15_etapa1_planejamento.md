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

#### 3.1.1 Definição do problema

Seja $G = (V, E)$ um grafo direcionado e ponderado, em que cada aresta $(v, w) \in E$ tem um peso $d_{vw}$, e seja $s \in V$ um vértice de origem, chamado **raiz**. O comprimento de um caminho é a soma dos pesos das suas arestas. O **problema do caminho mínimo com origem única** consiste em determinar, para todo vértice $v \in V$, o menor comprimento de um caminho de $s$ até $v$.

Os dois algoritmos produzem as mesmas saídas:

- `dist[v]`: comprimento do caminho mínimo de $s$ até $v$. Vale $\infty$ se $v$ não é alcançável a partir de $s$;
- `pred[v]`: predecessor de $v$ nesse caminho, ou seja, o vértice imediatamente anterior a $v$.

O vetor `pred[ ]` define a **árvore de caminhos mínimos** com raiz $s$. O caminho até qualquer vértice é recuperado seguindo `pred[ ]` de trás para frente.

#### 3.1.2 Conceitos utilizados

- **Corte de S:** dado $S \subseteq V$, $\text{corte}(S) = \{\, (v, w) \in E \mid v \in S \text{ e } w \notin S \,\}$, ou seja, as arestas que saem de $S$.
- **Potencial:** número associado a cada vértice. Nos dois algoritmos, é o próprio `dist[ ]`.
- **Arco tenso, relaxado e justo:** em relação a `dist[ ]`, um arco $(v, w)$ está:
  - **tenso** se $\text{dist}[v] + d_{vw} < \text{dist}[w]$;
  - **relaxado** se $\text{dist}[v] + d_{vw} \geq \text{dist}[w]$;
  - **justo** se $\text{dist}[v] + d_{vw} = \text{dist}[w]$.
- **Relaxação:** corrigir um arco tenso, fazendo $\text{dist}[w] \leftarrow \text{dist}[v] + d_{vw}$ e $\text{pred}[w] \leftarrow v$.
- **Ciclo de custo negativo:** ciclo cuja soma dos pesos é negativa. Se o caminho de $s$ até $v$ pode passar por ele, não existe caminho mínimo até $v$, porque cada volta no ciclo reduz o custo sem limite.

#### 3.1.3 Algoritmo de Dijkstra

**Pré-condição:** todos os pesos são não negativos.

**Estratégia:** é gulosa. O algoritmo mantém um conjunto $S$ de vértices explorados, cuja distância já é definitiva:

1. Inicialmente, $\text{dist}[v] = \infty$ e $\text{pred}[v]$ indefinido para todo $v$. Depois, $\text{dist}[s] = 0$ e $S = \{s\}$.
2. A cada iteração, entre as arestas do $\text{corte}(S)$, escolhe a aresta $(v, w)$ que minimiza a estimativa $\text{dist}[v] + d_{vw}$.
3. Fixa $\text{dist}[w]$ com esse valor, faz $\text{pred}[w] = v$ e insere $w$ em $S$.
4. Repete por $|V| - 1$ iterações, uma por vértice fixado além da raiz.

**Justificativa:** com pesos não negativos, nenhum caminho alternativo até $w$ pode ser mais curto que a menor estimativa do corte, porque qualquer aresta adicional só aumenta o comprimento. Por isso, a distância de $w$ pode ser fixada no momento em que ele entra em $S$, e nunca mais precisa ser revista.

**Complexidade:** $O(n^2)$ numa implementação trivial, com $n = |V|$.

**Limitação:** com peso negativo, um vértice pode ser fixado com uma distância maior que a de outro caminho que passa por uma aresta negativa, e o Dijkstra não corrige isso. Somar uma constante a todos os pesos não resolve, porque penaliza mais os caminhos com mais arestas e altera a resposta.

#### 3.1.4 Algoritmo de Bellman-Ford

Também é chamado de **Ford-Moore-Bellman**, por ter sido proposto independentemente por Ford (1956), Moore (1957) e Bellman (1958).

**Pré-condição:** aceita pesos negativos, desde que não exista ciclo de custo negativo alcançável a partir de $s$. Se existir, o algoritmo detecta a situação.

**Estratégia:** é de programação dinâmica, baseada no princípio da relaxação:

1. Inicialmente, $\text{dist}[v] = \infty$ e $\text{pred}[v]$ indefinido para todo $v$. Depois, $\text{dist}[s] = 0$.
2. A cada iteração, examina todas as arestas do grafo e relaxa as que estiverem tensas.
3. Repete por até $|V| - 1$ iterações.

**Justificativa do número de iterações:** sem ciclo negativo, todo caminho mínimo é simples e tem no máximo $|V| - 1$ arestas. Cada iteração garante pelo menos mais uma aresta correta nesse caminho.

**Parada antecipada:** se uma iteração inteira não altera nenhuma distância, as distâncias já são definitivas, e o algoritmo termina antes.

**Detecção de ciclo negativo:** se ainda houver atualização na última iteração, algum caminho estaria usando $|V|$ ou mais arestas, o que só é possível com um ciclo de custo negativo. Nesse caso, não existe caminho mínimo.

**Ordem das arestas:** qualquer ordem fixa produz o mesmo resultado final. A ordem afeta apenas os valores intermediários e o número de iterações.

**Complexidade:** $O(n \cdot m)$, com $n = |V|$ e $m = |E|$: até $n - 1$ iterações, cada uma examinando as $m$ arestas.

### 3.2 Verificação de Conectividade: BFS e DFS

#### 3.2.1 Definição do problema

Seja $G = (V, E)$ um grafo e $s \in V$ um vértice de origem. O problema é decidir se $G$ é **conexo**, ou seja, se existe caminho entre todo par de vértices. Se não for, o objetivo é identificar seus **componentes conexos**.

Os dois algoritmos produzem as mesmas saídas:

- `visitado[v]`: indica se $v$ é alcançável a partir de $s$;
- `pred[v]`: vértice pelo qual $v$ foi descoberto.

O vetor `pred[ ]` define a **árvore de busca** com raiz $s$. Ela tem o mesmo papel da árvore de caminhos mínimos da seção 3.1: `dist[v]` $= \infty$ lá corresponde a `visitado[v]` $=$ falso aqui.

#### 3.2.2 Conceitos utilizados

- **Grafo conexo:** existe caminho entre todo par de vértices.
- **Componente conexo:** subgrafo conexo maximal. Um grafo desconexo tem 2 ou mais componentes.
- **Fortemente conexo:** caso direcionado em que existe caminho de $v$ até $w$ e de $w$ até $v$, para todo par $v, w$.
- **Alcançabilidade:** $w$ é alcançável a partir de $v$ se existe caminho de $v$ até $w$.

#### 3.2.3 BFS (*Breadth-First Search*, busca em largura)

**Estratégia:** usa uma **fila** (FIFO, *First In, First Out*):

1. Marca $s$ e o insere na fila.
2. Remove o vértice $v$ do início da fila e insere no fim os vizinhos de $v$ ainda não marcados, marcando cada um.
3. Repete até a fila esvaziar.

**Propriedade:** explora o grafo em camadas e obtém a **distância geodésica**, que é o menor número de arestas de $s$ até cada vértice. Foi usada no Edmonds-Karp e no Dinic.

**Complexidade:** $O(n + m)$ com lista de adjacência e $O(n^2)$ com matriz de adjacência.

#### 3.2.4 DFS (*Depth-First Search*, busca em profundidade)

**Estratégia:** usa uma **pilha** (LIFO, *Last In, First Out*), que pode ser a pilha da recursão:

1. Marca $s$.
2. Avança para um vizinho ainda não marcado, indo o mais fundo possível.
3. Quando não há mais vizinhos não marcados, retrocede.

**Propriedade:** não garante o menor número de arestas, mas permite **detectar ciclos**, como na marcação 0/1/2 da ordenação topológica. Foi usada no Ford-Fulkerson.

**Complexidade:** $O(n + m)$ com lista de adjacência e $O(n^2)$ com matriz de adjacência.

#### 3.2.5 Verificação de conectividade

- **Não direcionado:** busca a partir de $s$. Se todos os vértices forem visitados, $G$ é conexo. Se não, recomeça a busca a partir de um vértice não visitado. O número de buscas iniciadas é o número de componentes.
- **Direcionado:** $G$ é fortemente conexo se a busca a partir de $s$ alcança todos os vértices tanto em $G$ quanto no grafo reverso $G^T$, com as arestas invertidas.

### 3.3 Rotas com Múltiplos POIs: TSP e VRP

POI = *Point of Interest* (ponto de interesse). TSP = *Traveling Salesman Problem* (Problema do Caixeiro Viajante). VRP = *Vehicle Routing Problem* (Problema de Roteamento de Veículos).

#### 3.3.1 Definição do problema

Seja $G = (V, E)$ um grafo ponderado em que cada aresta $(v, w)$ tem um custo $d_{vw}$. Seja $P \subseteq V$ um conjunto de POIs que precisam ser visitados, e seja $s \in V$ o ponto de partida, chamado **depósito** ou **centro de distribuição**. O problema é encontrar a rota, ou o conjunto de rotas, de menor custo total que visita todos os POIs e retorna a $s$.

As saídas são:

- `rota`: sequência ordenada de POIs;
- `custo total`: soma dos pesos das arestas percorridas.

Antes de resolver o problema, constrói-se a **matriz de distâncias** entre os POIs com os algoritmos de caminho mínimo da seção 3.1: Dijkstra ou Bellman-Ford a partir de cada POI, ou o Floyd-Warshall diretamente para todos os pares.

#### 3.3.2 Conceitos utilizados

- **Ciclo hamiltoniano:** ciclo que passa por todos os vértices exatamente uma vez.
- **Grafo hamiltoniano:** grafo que possui um ciclo hamiltoniano. As condições suficientes vistas em aula são os teoremas de **Dirac** e de **Ore** e o **fecho hamiltoniano**. Essas condições garantem que o ciclo existe, mas não dizem como encontrá-lo.
- **Estratégia gulosa:** a cada passo, escolhe a melhor opção local, como no exemplo de Manaus a São Paulo. É rápida, mas não garante a solução ótima.
- **Heurística:** método que encontra uma solução boa, sem garantia de ser a ótima.

#### 3.3.3 TSP (Problema do Caixeiro Viajante)

**Problema:** encontrar o ciclo hamiltoniano de custo mínimo sobre os POIs, com um único veículo e sem restrição de capacidade.

**Complexidade do problema:** é **NP-difícil**, ou seja, não se conhece algoritmo polinomial para resolvê-lo. A força bruta testa $(n - 1)!/2$ rotas, o que só é viável para poucos POIs.

**Estratégia gulosa, ou vizinho mais próximo:**

1. Parte de $s$.
2. A cada passo, vai até o POI não visitado mais próximo.
3. Depois de visitar todos, retorna a $s$.

Essa heurística custa $O(n^2)$, mas pode gerar rotas piores que a ótima.

#### 3.3.4 VRP (Problema de Roteamento de Veículos)

**Problema:** generaliza o TSP para $k$ veículos que saem do depósito $s$. Cada POI é atendido por exatamente um veículo, e cada rota começa e termina em $s$. Pode haver restrição de capacidade (o **CVRP**, *Capacitated VRP*, Problema de Roteamento de Veículos Capacitado), em que a demanda atendida em cada rota não pode ultrapassar a capacidade do veículo.

**Complexidade do problema:** também é **NP-difícil**, porque com $k = 1$ e sem capacidade o VRP é o próprio TSP.

**Estratégia:**

1. Agrupar os POIs por veículo, respeitando a capacidade.
2. Roteirizar cada grupo como um TSP.

### 3.4 Modelagem UML — Motor de Algoritmos

O motor de algoritmos adota o padrão **Strategy**: a interface `Algoritmo` define o contrato `executar(g, s)`, e cada estratégia o implementa. O `MotorDeAlgoritmos` agrega as estratégias disponíveis e as seleciona por nome, além de montar a **matriz de distâncias** entre POIs (reutilizada pela seção 3.3).

- **Caminho mínimo (seção 3.1):** `Dijkstra` e `BellmanFord`.
- **Conectividade (seção 3.2):** `BFS` e `DFS`.
- **Múltiplos POIs (seção 3.3):** `VizinhoMaisProximo` (TSP) e `RoteadorVRP` (VRP/CVRP), sendo que o `VizinhoMaisProximo` depende do `Dijkstra` para obter a matriz de distâncias.

Cada execução devolve um `Resultado` (classe abstrata) especializado conforme o algoritmo: `ResultadoCaminhoMinimo`, `ResultadoConectividade` ou `ResultadoRota`. As entidades `Grafo`, `Vertice`, `Aresta` e `POI` são as estruturas da Tarefa 2, sobre as quais os algoritmos operam.

```mermaid
classDiagram
    direction TB

    class MotorDeAlgoritmos {
        -Map~String, Algoritmo~ algoritmos
        +executar(nome, g, s) Resultado
        +matrizDistancias(g, pois) double[][]
    }

    class Algoritmo {
        <<interface>>
        +executar(g: Grafo, s: Vertice) Resultado
    }

    class Dijkstra
    class BellmanFord
    class BFS
    class DFS
    class VizinhoMaisProximo
    class RoteadorVRP {
        -int numVeiculos
        -int capacidade
    }

    class Grafo {
        -List~Vertice~ vertices
        -Map~Vertice, List~Aresta~~ adjacencia
        -bool direcionado
        +adicionarVertice(v)
        +adicionarAresta(a)
        +vizinhos(v) List~Aresta~
        +reverso() Grafo
    }

    class Vertice {
        -int id
        -String nome
    }

    class Aresta {
        -Vertice origem
        -Vertice destino
        -double peso
    }

    class POI {
        -double latitude
        -double longitude
        -int demanda
    }

    class Resultado {
        <<abstract>>
    }

    class ResultadoCaminhoMinimo {
        -Map~Vertice, double~ dist
        -Map~Vertice, Vertice~ pred
        -bool cicloNegativo
        +caminhoAte(v) List~Vertice~
    }

    class ResultadoConectividade {
        -Map~Vertice, bool~ visitado
        -int numComponentes
        +ehConexo() bool
    }

    class ResultadoRota {
        -List~List~POI~~ rotas
        -double custoTotal
    }

    MotorDeAlgoritmos o-- Algoritmo : algoritmos

    Algoritmo <|.. Dijkstra
    Algoritmo <|.. BellmanFord
    Algoritmo <|.. BFS
    Algoritmo <|.. DFS
    Algoritmo <|.. VizinhoMaisProximo
    Algoritmo <|.. RoteadorVRP

    Algoritmo ..> Grafo : usa
    Algoritmo ..> Resultado : cria
    VizinhoMaisProximo ..> Dijkstra : matriz de distâncias

    Grafo "1" *-- "*" Vertice
    Grafo "1" *-- "*" Aresta
    Aresta "*" --> "2" Vertice
    Vertice <|-- POI

    Resultado <|-- ResultadoCaminhoMinimo
    Resultado <|-- ResultadoConectividade
    Resultado <|-- ResultadoRota
```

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
