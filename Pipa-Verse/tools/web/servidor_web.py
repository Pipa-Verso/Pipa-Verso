import http.server
import os
import socketserver
import struct
import sys
import urllib.parse

ROOT = r"D:\Pipa Verse\PipaVerse-Web\Build\Web"
PORT = 8080

def gzip_uncompressed_size(path):
    try:
        with open(path, "rb") as f:
            magic = f.read(2)
            if magic != b"\x1f\x8b":
                return 0
            f.seek(-4, os.SEEK_END)
            return struct.unpack("<I", f.read(4))[0]
    except Exception:
        return 0

class UnityWebHandler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=ROOT, **kwargs)

    def do_POST(self):
        if self.path.startswith("/_log"):
            length = int(self.headers.get("Content-Length", "0"))
            body = self.rfile.read(length).decode("utf-8", errors="replace")
            print(f"[NAVEGADOR] {body}", flush=True)
            self.send_response(204)
            self.end_headers()
            return
        self.send_response(404)
        self.end_headers()

    def end_headers(self):
        clean_path = urllib.parse.urlsplit(self.path).path
        path = self.translate_path(clean_path)
        if path.endswith(".unityweb") and os.path.isfile(path):
            ulen = gzip_uncompressed_size(path)
            if ulen > 0:
                self.send_header("Content-Encoding", "gzip")
                self.send_header("X-Uncompressed-Length", str(ulen))
            if path.endswith(".wasm.unityweb"):
                self.send_header("Content-Type", "application/wasm")
            elif path.endswith(".js.unityweb"):
                self.send_header("Content-Type", "application/javascript")
            elif path.endswith(".data.unityweb"):
                self.send_header("Content-Type", "application/octet-stream")
        self.send_header("Cache-Control", "no-store, no-cache, must-revalidate, max-age=0")
        super().end_headers()

class ThreadingHTTPServer(socketserver.ThreadingMixIn, http.server.HTTPServer):
    daemon_threads = True
    allow_reuse_address = True

if __name__ == "__main__":
    os.chdir(ROOT)
    server = ThreadingHTTPServer(("127.0.0.1", PORT), UnityWebHandler)
    url = f"http://localhost:{PORT}/?t=4"
    print(f"Servidor WebGL Pipa Verse rodando em {url}", flush=True)
    if "--no-open" not in sys.argv:
        import webbrowser
        webbrowser.open(url)
    server.serve_forever()
