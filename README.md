# Visualizador Interativo de Malha Viária OSM (Leaflet.js)

Interface visual interativa desenvolvida com **Leaflet.js** e **OpenStreetMap (OSM)** para renderização e inspeção de grafos de vias a partir de arquivos `export.geojson`.

---

## 📁 Estrutura de Arquivos

```text
.
├── export.geojson          # Arquivo GeoJSON exportado do OpenStreetMap (ex: Overpass Turbo)
├── index.html              # Interface web com Leaflet.js, popup interativo e painel HUD
├── server.py               # Servidor HTTP local (Python standard library) com suporte a CORS e GeoJSON
├── process.py              # Utilitário opcional para extração/filtragem de arestas
└── README.md               # Instruções de execução e documentação
```

---

## 🚀 Como Executar

### Pré-requisitos
- **Python 3.x** instalado.
- Conexão com a internet para carregar os tiles do OpenStreetMap e a biblioteca Leaflet via CDN.

### Passo 1: Iniciar o Servidor Local
Na raiz do projeto, execute o comando:

```bash
python server.py
```

O terminal exibirá a URL do servidor (por padrão `http://localhost:8000`).

### Passo 2: Acessar a Aplicação
Abra seu navegador em:
👉 **[http://localhost:8000](http://localhost:8000)**

---

## ✨ Recursos Implementados

1. **Camada Base de Tiles:**
   - Mapa dinâmico global do **OpenStreetMap** (`https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png`).
   - Container `#map` ocupando `100vw` x `100vh` em tela cheia.

2. **Renderização com Leaflet `L.geoJSON()`:**
   - Leitura nativa e assíncrona do arquivo `export.geojson`.
   - Renderização otimizada com backend Canvas (`preferCanvas: true`), garantindo alta fluidez mesmo com milhares de segmentos de vias.

3. **Enquadramento e Bounding Box Automáticos (`map.fitBounds`):**
   - Ao carregar os dados, o mapa calcula a bounding box de todas as vias e ajusta automaticamente o nível de zoom e centro.
   - Botão **"Centralizar Vias"** no painel flutuante para redefinir o enquadramento a qualquer momento.

4. **Estilização Clara das Vias:**
   - Arestas estilizadas com cor `#2B6CB0` (azul nítido), espessura de `3px`, opacidade `0.75` e junções arredondadas.
   - Efeito visual de destaque (hover) em cor contrastante (`#DD6B20` e espessura `5px`) ao passar o mouse.

5. **Popups Informativos Interativos:**
   - Ao clicar sobre qualquer via, um popup exibe suas propriedades OSM:
     - Nome da via (`name`);
     - Categoria viária (`highway`);
     - Identificador OSM (`id` / `@id`);
     - Atributos adicionais quando disponíveis (`oneway`, `maxspeed`, `lanes`, `surface`, `lit`, etc.).

6. **Camada Opcional de Nós/Semáforos:**
   - Controle tipo checkbox para alternar a exibição dos nós pontuais (`Point`), renderizados como marcadores circulares sutis.
