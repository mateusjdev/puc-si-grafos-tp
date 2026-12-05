# Etapa 1 — Modelagem e Planejamento da Solução

<!-- Identificação do grupo, tema escolhido (Tema 2: Otimização de Rotas Urbanas com Base em Mapas) e link do repositório Git -->

---

## 1. Descrição do Problema e Especificação dos Dados (Tarefa 1 — Member 1)

### 1.1 Contextualização do Problema

O crescimento contínuo dos centros urbanos torna o planejamento eficiente de deslocamentos um desafio central para a mobilidade cotidiana, serviços de entrega, transporte de emergência e logística urbana. Em uma malha viária real, escolher um bom trajeto entre dois ou mais pontos exige lidar simultaneamente com sentidos obrigatórios de circulação (vias de mão única e mão dupla), hierarquia de vias, diferentes limites de velocidade, possíveis trechos desconectados e múltiplas paradas intermediárias.

Inserido no **Tema 2 (Otimização de Rotas Urbanas com Base em Mapas)**, este projeto propõe o desenvolvimento de uma ferramenta computacional capaz de modelar uma malha viária urbana real como um grafo direcionado e ponderado, permitindo calcular e visualizar rotas otimizadas a partir de pontos geográficos selecionados pelo usuário. O problema consiste em, dada uma base geoespacial real e uma sequência de dois ou mais pontos de interesse (POIs), determinar o trajeto válido de menor custo — considerando como critério de otimização tanto a **menor distância física (em metros)** quanto o **menor tempo teórico de deslocamento (em segundos)**.

Para atender às diretrizes técnicas do projeto, a solução tem como objetivos principais:

- **Ingestão de dados geográficos reais:** ler, validar e converter arquivos GeoJSON provenientes do OpenStreetMap em uma representação computacional de grafo, preservando a topologia de interseções e os atributos viários relevantes.
- **Implementação própria em C#:** construir do zero as estruturas de dados do grafo (lista de adjacência) e os algoritmos de busca e roteamento, sem uso de bibliotecas prontas de grafos.
- **Roteamento confiável e multi-ponto:** mapear cliques geográficos arbitrários para o vértice viário mais próximo (*Snap to Nearest Node*), validar previamente a conectividade entre origem e destino (BFS/DFS), calcular caminhos mínimos via **Dijkstra** (com **Bellman-Ford** como base comparativa de desempenho) e ordenar rotas com múltiplos POIs por meio da heurística do Vizinho Mais Próximo (TSP/VRP).
- **Visualização interativa e análise experimental:** expor o motor de roteamento em uma API REST integrada a uma interface web em **Leaflet.js**, coletando métricas de tempo de execução, vértices visitados, arestas exploradas e memória estimada para análise no relatório técnico.

Como premissa de escopo, a malha viária é tratada sob uma perspectiva **estática**: fatores dinâmicos como congestionamentos em tempo real, tempos semafóricos, condições climáticas e restrições temporárias de conversão não são incorporados inicialmente, de modo que os tempos calculados correspondem a estimativas teóricas baseadas na extensão dos trechos e nos limites de velocidade das vias.

### 1.2 Dados de Entrada (OpenStreetMap / GeoJSON)

A malha viária utilizada como entrada provém do **OpenStreetMap (OSM)**, base cartográfica colaborativa de dados geoespaciais abertos. Os recortes viários são extraídos por meio de ferramentas como **Overpass API**, **Geofabrik** ou **QGIS** (filtrando elementos que contenham a tag `highway`) e exportados no formato padronizado **GeoJSON (RFC 7946)** em arquivos com extensão `.geojson`.

Como área geográfica de referência para os testes e demonstrações do sistema, adota-se um recorte urbano de **Belo Horizonte (MG)** — compatível com o *bounding box* exemplificado nos contratos da API (Seção 4.3: latitudes entre `-20.0150` e `-19.8100` e longitudes entre `-44.0450` e `-43.8600`). Ainda assim, o módulo de parsing é projetado de maneira agnóstica à cidade, podendo carregar qualquer recorte urbano que respeite o mesmo esquema GeoJSON.

#### Estrutura Esperada do Arquivo `.geojson`

O arquivo de entrada deve possuir um objeto raiz do tipo `FeatureCollection` contendo um vetor `features`. Cada elemento desse vetor representa uma via (ou trecho de via) com os seguintes campos essenciais:

- **`type`:** valor literal `"Feature"`.
- **`id`** *(opcional)*: identificador original da feição no OpenStreetMap (ex.: `"way/123456789"`).
- **`geometry`:** objeto geográfico contendo:
  - `type`: espera-se `"LineString"` para segmentos viários lineares;
  - `coordinates`: sequência ordenada de pelo menos dois pares numéricos no formato **`[longitude, latitude]`**.
- **`properties`:** dicionário de atributos (tags OSM) associados à via, incluindo `highway`, `oneway`, `maxspeed`, `lanes`, além de tags auxiliares como `name` e `junction`.

> **Atenção à ordem das coordenadas (RFC 7946):** o padrão GeoJSON define cada posição como `[longitude, latitude]` (eixo X seguido do eixo Y), ordem inversa à convenção geográfica `(latitude, longitude)` adotada na entidade `Vertice` e no cálculo da distância de Haversine. O parser realiza essa inversão explicitamente durante a leitura.

Abaixo apresenta-se um exemplo simplificado de entrada esperada:

```json
{
  "type": "FeatureCollection",
  "features": [
    {
      "type": "Feature",
      "id": "way/4821901",
      "geometry": {
        "type": "LineString",
        "coordinates": [
          [-43.93780, -19.92080],
          [-43.93695, -19.92145],
          [-43.93610, -19.92210]
        ]
      },
      "properties": {
        "name": "Avenida Afonso Pena",
        "highway": "primary",
        "oneway": "yes",
        "maxspeed": "60",
        "lanes": "3"
      }
    }
  ]
}
```

### 1.3 Atributos Viários Processados

Por se tratar de uma base colaborativa, arquivos exportados do OpenStreetMap frequentemente contêm tags ausentes, formatos textuais heterogêneos e feições não destinadas ao tráfego motorizado. Para garantir consistência na construção do grafo e respeitar as pré-condições matemáticas da Seção 2.1 (em especial $v(e) > 0$), o parser aplica regras determinísticas de filtragem, normalização e preenchimento padrão (*fallback*).

| Atributo OSM | Papel no Grafo | Valores Comuns no OSM | Regra de Fallback / Tratamento |
| :--- | :--- | :--- | :--- |
| `highway` | Filtra vias trafegáveis e define `tipoVia` na `Aresta` | `"primary"`, `"secondary"`, `"residential"`, `"footway"` | Se ausente ou fora da lista de vias veiculares permitidas, a *feature* é descartada |
| `oneway` | Define a direcionalidade (1 aresta ou 2 arestas opostas) | `"yes"`, `"no"`, `"-1"`, `"1"`, `"true"` | Assume mão dupla, exceto em `highway=motorway`, `motorway_link` ou `junction=roundabout` (mão única direta) |
| `maxspeed` | Define `velocidadeMaxima` (km/h) e calcula o peso `tempo` | `"60"`, `"60 km/h"`, `"30 mph"` | Aplica velocidade padrão inferida pela tabela de hierarquia do atributo `highway` |
| `lanes` | Metadado complementar (`quantidadeFaixas`) na `Aresta` | `"1"`, `"2"`, `"3"`, `"4"` | Quando ausente ou inválido, armazena `null` (`int?`), sem impedir a criação da aresta |

#### Regras Detalhadas por Atributo

1. **`highway` (Tipo e hierarquia da via):**
   - **Vias aceitas (malha veicular):** `motorway`, `motorway_link`, `trunk`, `trunk_link`, `primary`, `primary_link`, `secondary`, `secondary_link`, `tertiary`, `tertiary_link`, `residential`, `unclassified`, `living_street` e `service`.
   - **Vias descartadas:** feições voltadas a pedestres, ciclistas ou obras sem circulação veicular (`footway`, `pedestrian`, `steps`, `path`, `cycleway`, `bridleway`, `track`, `proposed`, `construction`).
   - O valor normalizado (em minúsculas) é armazenado no campo `tipoVia` (`string`) da classe `Aresta`.

2. **`oneway` (Sentido de circulação):**
   - **`"yes"`, `"1"` ou `"true"` (mão única direta):** para uma sequência de vértices $[v_0, v_1, \dots, v_k]$, cria-se apenas a aresta direcionada $(v_i \to v_{i+1})$ para cada segmento consecutivo.
   - **`"-1"` ou `"reverse"` (mão única reversa):** cria-se apenas a aresta direcionada no sentido oposto à ordem do `LineString`, ou seja, $(v_{i+1} \to v_i)$.
   - **`"no"`, `"0"`, `"false"` ou ausente (mão dupla):** criam-se duas arestas direcionadas independentes, $(v_i \to v_{i+1})$ e $(v_{i+1} \to v_i)$, exceto quando a feição possuir `highway` igual a `motorway`/`motorway_link` ou `junction` igual a `roundabout`, casos em que o padrão OSM implica sentido único direto.

3. **`maxspeed` (Velocidade máxima):**
   - O valor textual é higienizado para extrair a parte numérica positiva em km/h (ex.: `"60 km/h"` $\to 60{,}0$; valores expressos em milhas por hora, como `"30 mph"`, são convertidos multiplicando por $1{,}60934$).
   - Caso a tag esteja ausente, vazia ou contenha valores não numéricos (ex.: `"BR:urban"`, `"signals"`), utiliza-se uma tabela de velocidades padrão urbanas baseada na hierarquia de `highway`, assegurando sempre $v(e) > 0$:

| Categoria `highway` | Velocidade Padrão (km/h) |
| :--- | :---: |
| `motorway` | 80 |
| `trunk` | 70 |
| `primary` | 60 |
| `secondary` | 50 |
| `tertiary`, `*_link` | 40 |
| `residential`, `unclassified` | 30 |
| `living_street`, `service` | 20 |
| Outros casos válidos | 40 |

4. **`lanes` (Quantidade de faixas):**
   - Converte-se o valor textual para um inteiro positivo (`int`). Caso contenha valores inválidos, negativos, zero ou esteja ausente, o campo `quantidadeFaixas` da `Aresta` recebe `null` (`int?`), mantendo fidelidade aos dados originais e viabilizando extensões futuras (como penalidades por capacidade de via).

#### Conversão Geométrica (`LineString` para Vértices e Arestas)

Cada `LineString` válido contém uma lista ordenada de coordenadas $[p_0, p_1, \dots, p_k]$ com $k \ge 1$. Durante a transformação para o grafo:

1. **Deduplicação de vértices:** cada par `(latitude, longitude)` é normalizado a uma precisão fixa (ex.: 6 casas decimais, equivalente a ~0,11 m no equador) para gerar uma chave de busca em um dicionário auxiliar. Se a coordenada já existir, reutiliza-se o `Vertice` existente; caso contrário, atribui-se um novo `id` sequencial (`long`) e registra-se o vértice no `Grafo`. Esse mecanismo assegura que cruzamentos entre diferentes `LineString` compartilhem exatamente o mesmo vértice, preservando a conectividade real das interseções.
2. **Segmentação e cálculo de pesos:** para cada par consecutivo $(v_i, v_{i+1})$, calcula-se a distância geodésica $d(e)$ em metros pela fórmula de Haversine (Seção 4.1) e o tempo teórico $t(e) = \frac{3{,}6 \cdot d(e)}{v(e)}$ em segundos (Seção 2.1).
3. **Instanciação de arestas:** conforme o sentido resolvido por `oneway`, instanciam-se uma ou duas instâncias de `Aresta(origem, destino, distancia, tempo, velocidadeMaxima, tipoVia, quantidadeFaixas)` e inserem-se no `Grafo`.

### 1.4 Modelagem UML — Parser (`GeoJsonParser`)

A arquitetura do módulo de ingestão e parsing foi modelada separando responsabilidades em quatro grupos: **orquestração do parsing**, **leitura/desserialização do arquivo `.geojson`**, **conversão de atributos e geometria** e **tratamento de exceções**.

- **`GeoJsonParser`:** fachada principal responsável por coordenar a leitura do arquivo (ou *stream*) `.geojson`, delegar a desserialização ao `GeoJsonFileReader` e acionar a transformação para devolver um objeto `Grafo` pronto para os algoritmos.
- **`GeoJsonFileReader` e DTOs (`GeoJsonFeatureCollection`, `GeoJsonFeature`, `GeoJsonGeometry`):** encapsulam a dependência de acesso a disco e desserialização JSON (via `System.Text.Json`), validando a estrutura raiz antes da conversão semântica.
- **`ConversorAtributos` e `AtributosVia` / `SentidoVia`:** interpretam e normalizam as tags `highway`, `oneway`, `maxspeed` e `lanes`, filtrando vias não trafegáveis e aplicando os *fallbacks* definidos na Seção 1.3.
- **`ConversorGeometria`:** valida geometrias `LineString` (mínimo de 2 pontos e faixas válidas de latitude $[-90, 90]$ e longitude $[-180, 180]$), calcula distância (Haversine) e tempo teórico entre vértices consecutivos e gera as instâncias de `Aresta`.
- **`TransformacaoDados`:** extrai os pares `[longitude, latitude]` (invertendo-os para `(latitude, longitude)`), mantém o índice espacial temporário de deduplicação de vértices (`Dictionary<string, Vertice>`), orquestra `ConversorAtributos` e `ConversorGeometria` para cada `GeoJsonFeature` e popula o `Grafo` (Seção 2.3) por meio de `AdicionarVertice` e `AdicionarAresta`.
- **Hierarquia de Exceções (`GeoJsonParseException`):** erros estruturais críticos (`ArquivoGeoJsonNaoEncontradoException` e `FormatoGeoJsonInvalidoException`) interrompem imediatamente a carga; inconsistências localizadas em uma feição específica (`GeometriaInvalidaException` e `AtributoViarioInvalidoException`) encapsulam o identificador da feição afetada (`featureId`), permitindo o registro em log e o descarte seguro da feição sem comprometer o restante do mapa (ou interrupção imediata em modo estrito).

```mermaid
classDiagram
    direction TB

    class GeoJsonParser {
        -GeoJsonFileReader _leitor
        -TransformacaoDados _transformador
        -bool _modoEstrito
        +GeoJsonParser(modoEstrito: bool)
        +ParseArquivo(caminhoArquivo: string) Grafo
        +ParseStream(stream: Stream) Grafo
    }

    class GeoJsonFileReader {
        +LerArquivo(caminhoArquivo: string) GeoJsonFeatureCollection
        +LerStream(stream: Stream) GeoJsonFeatureCollection
    }

    class GeoJsonFeatureCollection {
        +string Type
        +List~GeoJsonFeature~ Features
    }

    class GeoJsonFeature {
        +string? Id
        +string Type
        +GeoJsonGeometry? Geometry
        +Dictionary~string, object~ Properties
    }

    class GeoJsonGeometry {
        +string Type
        +double[][] Coordinates
    }

    class TransformacaoDados {
        -ConversorAtributos _conversorAtributos
        -ConversorGeometria _conversorGeometria
        -Dictionary~string, Vertice~ _indiceVertices
        -long _proximoIdVertice
        +ConstruirGrafo(colecao: GeoJsonFeatureCollection, modoEstrito: bool) Grafo
        -ObterOuCriarVertice(latitude: double, longitude: double, grafo: Grafo) Vertice
        -GerarChaveCoordenada(latitude: double, longitude: double) string
    }

    class ConversorAtributos {
        -Dictionary~string, double~ _velocidadesPadrao
        -HashSet~string~ _viasPermitidas
        +ViaTrafegavel(properties: Dictionary~string, object~) bool
        +Converter(properties: Dictionary~string, object~) AtributosVia
        +ResolverSentido(properties: Dictionary~string, object~, tipoVia: string) SentidoVia
        +ResolverVelocidadeMaxima(properties: Dictionary~string, object~, tipoVia: string) double
        +ResolverQuantidadeFaixas(properties: Dictionary~string, object~) int?
    }

    class ConversorGeometria {
        +ValidarLineString(geometria: GeoJsonGeometry?, featureId: string?) void
        +ConverterSegmentos(vertices: List~Vertice~, atributos: AtributosVia) List~Aresta~
        +CalcularDistanciaHaversine(origem: Vertice, destino: Vertice) double
        +CalcularTempoSegundos(distanciaMetros: double, velocidadeKmh: double) double
    }

    class AtributosVia {
        +string TipoVia
        +SentidoVia Sentido
        +double VelocidadeMaxima
        +int? QuantidadeFaixas
    }

    class SentidoVia {
        <<enumeration>>
        MaoDupla
        MaoUnicaDireta
        MaoUnicaReversa
    }

    class Grafo {
        +AdicionarVertice(vertice: Vertice) void
        +AdicionarAresta(aresta: Aresta) void
    }

    class Vertice {
        -long id
        -double latitude
        -double longitude
    }

    class Aresta {
        -Vertice origem
        -Vertice destino
        -double distancia
        -double tempo
        -double velocidadeMaxima
        -string tipoVia
        -int? quantidadeFaixas
    }

    class Exception {
        <<system>>
    }

    class GeoJsonParseException {
        <<exception>>
        +string? FeatureId
        +GeoJsonParseException(mensagem: string, featureId: string?)
    }

    class ArquivoGeoJsonNaoEncontradoException {
        <<exception>>
        +string CaminhoArquivo
    }

    class FormatoGeoJsonInvalidoException {
        <<exception>>
    }

    class GeometriaInvalidaException {
        <<exception>>
        +string? TipoGeometria
    }

    class AtributoViarioInvalidoException {
        <<exception>>
        +string NomeAtributo
    }

    GeoJsonParser *-- GeoJsonFileReader : utiliza
    GeoJsonParser *-- TransformacaoDados : delega
    GeoJsonParser ..> Grafo : retorna

    GeoJsonFileReader ..> GeoJsonFeatureCollection : desserializa
    GeoJsonFeatureCollection "1" *-- "*" GeoJsonFeature : features
    GeoJsonFeature "1" *-- "0..1" GeoJsonGeometry : geometry

    TransformacaoDados *-- ConversorAtributos : interpreta tags
    TransformacaoDados *-- ConversorGeometria : converte LineString
    TransformacaoDados ..> GeoJsonFeatureCollection : processa
    TransformacaoDados ..> Grafo : popula
    TransformacaoDados ..> Vertice : instancia/reutiliza
    TransformacaoDados ..> Aresta : adiciona

    ConversorAtributos ..> AtributosVia : cria
    AtributosVia --> SentidoVia : sentido
    ConversorGeometria ..> GeoJsonGeometry : valida
    ConversorGeometria ..> AtributosVia : utiliza
    ConversorGeometria ..> Vertice : recebe
    ConversorGeometria ..> Aresta : gera

    Exception <|-- GeoJsonParseException
    GeoJsonParseException <|-- ArquivoGeoJsonNaoEncontradoException
    GeoJsonParseException <|-- FormatoGeoJsonInvalidoException
    GeoJsonParseException <|-- GeometriaInvalidaException
    GeoJsonParseException <|-- AtributoViarioInvalidoException

    GeoJsonFileReader ..> ArquivoGeoJsonNaoEncontradoException : lança
    GeoJsonFileReader ..> FormatoGeoJsonInvalidoException : lança
    ConversorGeometria ..> GeometriaInvalidaException : lança
    ConversorAtributos ..> AtributoViarioInvalidoException : lança
```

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
