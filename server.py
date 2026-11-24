"""
Servidor HTTP local simples para a visualização com Leaflet.js.
- Serve index.html e export.geojson sem bloqueios de CORS.
- Configura MIME types adequados para GeoJSON e desabilita cache local.
- Totalmente autocontido, utilizando apenas a biblioteca padrão do Python.
"""

import http.server
import os
import shutil
import socketserver
import sys

PORT = 8000
DATA_FILE = "export.geojson"


class CustomHTTPHandler(http.server.SimpleHTTPRequestHandler):
    # Registra extensões comuns para garantir tipos MIME corretos
    extensions_map = http.server.SimpleHTTPRequestHandler.extensions_map.copy()
    extensions_map.update(
        {
            ".geojson": "application/geo+json",
            ".json": "application/json",
            ".js": "application/javascript",
            ".css": "text/css",
            ".html": "text/html",
        }
    )

    def end_headers(self):
        # Habilita CORS para requisições assíncronas do front-end
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("Access-Control-Allow-Methods", "GET, OPTIONS")
        self.send_header("Access-Control-Allow-Headers", "*")
        # Desabilita cache durante desenvolvimento
        self.send_header("Cache-Control", "no-cache, no-store, must-revalidate")
        self.send_header("Pragma", "no-cache")
        self.send_header("Expires", "0")
        super().end_headers()

    def do_OPTIONS(self):
        self.send_response(200, "OK")
        self.end_headers()


def check_environment():
    if not os.path.exists(DATA_FILE):
        if os.path.exists("sample_export.geojson"):
            print(
                f"[INFO] '{DATA_FILE}' não encontrado. Criando cópia a partir de 'sample_export.geojson'..."
            )
            shutil.copy("sample_export.geojson", DATA_FILE)
        elif os.path.exists("export-old.geojson"):
            print(
                f"[INFO] '{DATA_FILE}' não encontrado. Criando cópia a partir de 'export-old.geojson'..."
            )
            shutil.copy("export-old.geojson", DATA_FILE)
        else:
            print(
                f"[AVISO] '{DATA_FILE}' não encontrado na raiz. O mapa aguardará o arquivo para exibir as vias."
            )
    else:
        size_mb = os.path.getsize(DATA_FILE) / (1024 * 1024)
        print(f"[OK] Arquivo '{DATA_FILE}' detectado ({size_mb:.2f} MB).")


def run_server(port=PORT):
    check_environment()

    current_port = port
    httpd = None

    # Tenta subir na porta configurada ou nas subsequentes caso esteja ocupada
    for attempt in range(5):
        try:
            httpd = socketserver.TCPServer(("", current_port), CustomHTTPHandler)
            break
        except OSError:
            current_port += 1

    if not httpd:
        print(
            f"[ERRO] Não foi possível iniciar o servidor nas portas {port}-{current_port-1}."
        )
        sys.exit(1)

    url = f"http://localhost:{current_port}"
    print("\n" + "=" * 64)
    print("   Visualizador de Malha Viária OSM - Leaflet.js")
    print("=" * 64)
    print(f" Servidor ativo em: {url}")
    print(f" Abra no navegador: {url}/index.html")
    print(" Pressione CTRL+C para encerrar.")
    print("=" * 64 + "\n")

    try:
        httpd.serve_forever()
    except KeyboardInterrupt:
        print("\n[INFO] Servidor finalizado.")
        httpd.server_close()


if __name__ == "__main__":
    p = int(sys.argv[1]) if len(sys.argv) > 1 and sys.argv[1].isdigit() else PORT
    run_server(p)
