# Servidor local (só 127.0.0.1:8765) que recebe da aba do Sketchfab os links de download e baixa os .glb para cenarios/Casas/Predios.
import http.server, json, os, threading, urllib.request
DEST = r"D:\Pipa Verse\Pipa-Verse\cenarios\Casas\Predios"
LOG = os.path.join(os.path.dirname(__file__), "srv", "log.txt")
def baixa(nome, u):
    alvo = os.path.join(DEST, nome + ".glb")
    try:
        urllib.request.urlretrieve(u, alvo + ".part"); os.replace(alvo + ".part", alvo); r = f"{nome} {os.path.getsize(alvo)//1000000} MB"
    except Exception as e: r = f"{nome} ERRO {type(e).__name__}"
    open(LOG, "a", encoding="utf-8").write(r + "\n")
class H(http.server.BaseHTTPRequestHandler):
    def _cors(self):
        self.send_header("Access-Control-Allow-Origin", "https://sketchfab.com"); self.send_header("Access-Control-Allow-Methods", "POST, OPTIONS")
        self.send_header("Access-Control-Allow-Headers", "content-type"); self.send_header("Access-Control-Allow-Private-Network", "true")
    def do_OPTIONS(self): self.send_response(204); self._cors(); self.end_headers()
    def do_POST(self):
        d = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
        for nome, u in d.items(): threading.Thread(target=baixa, args=(nome, u)).start()
        self.send_response(200); self._cors(); self.end_headers(); self.wfile.write(b"ok")
    def log_message(self, *a): pass
http.server.ThreadingHTTPServer(("127.0.0.1", 8765), H).serve_forever()
