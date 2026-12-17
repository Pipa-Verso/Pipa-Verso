"""Servidor HTTP local de downloads para testar o atualizador.

É o http.server do Python com suporte a Range (o do Python puro ignora Range) e
falhas de propósito, cada uma só no PRIMEIRO pedido do arquivo:
  --cortar  <trecho-do-caminho>=<bytes>   fecha a conexão depois de N bytes
  --corromper <trecho-do-caminho>          troca bytes do conteúdo (hash errado)
  --sumir   <trecho-do-caminho>            responde 404 sempre
Cada pedido sai numa linha: PEDIDO <caminho> range=<cabeçalho> -> <status>

  python servidor_downloads.py --pasta <saida do empacotar> --porta 8791
"""
from __future__ import annotations

import argparse
import functools
import http.server
import os
import sys
import threading

FALHAS = {"cortar": {}, "corromper": set(), "sumir": set()}
JA_FALHOU: set[str] = set()
TRAVA = threading.Lock()


def primeira_vez(chave: str) -> bool:
    with TRAVA:
        if chave in JA_FALHOU:
            return False
        JA_FALHOU.add(chave)
        return True


class Manipulador(http.server.SimpleHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, fmt, *args):  # silencioso: usamos o nosso log
        pass

    def log(self, status):
        print(f"PEDIDO {self.path} range={self.headers.get('Range', '-')} -> {status}", flush=True)

    def do_GET(self):
        caminho = self.translate_path(self.path)
        for t in FALHAS["sumir"]:
            if t in self.path:
                self.log(404)
                self.send_error(404)
                return
        if not os.path.isfile(caminho):
            self.log(404)
            self.send_error(404)
            return
        tam = os.path.getsize(caminho)
        ini, fim = 0, tam - 1
        status = 200
        rng = self.headers.get("Range")
        if rng and rng.startswith("bytes="):
            a, _, b = rng[6:].partition("-")
            ini = int(a) if a else 0
            fim = int(b) if b else tam - 1
            if ini >= tam:
                self.log(416)
                self.send_response(416)
                self.send_header("Content-Range", f"bytes */{tam}")
                self.send_header("Content-Length", "0")
                self.end_headers()
                return
            status = 206
        n = fim - ini + 1
        corte = None
        for t, b in FALHAS["cortar"].items():
            if t in self.path and primeira_vez("cortar:" + t):
                corte = b
        corromper = any(t in self.path and primeira_vez("corromper:" + t) for t in FALHAS["corromper"])
        self.log(status if corte is None else f"{status} (corta em {corte} B)" if not corromper else status)
        self.send_response(status)
        self.send_header("Content-Type", "application/octet-stream")
        self.send_header("Content-Length", str(n))
        self.send_header("Accept-Ranges", "bytes")
        if status == 206:
            self.send_header("Content-Range", f"bytes {ini}-{fim}/{tam}")
        self.end_headers()
        enviados = 0
        with open(caminho, "rb") as f:
            f.seek(ini)
            while enviados < n:
                bloco = f.read(min(1 << 16, n - enviados))
                if not bloco:
                    break
                if corromper and enviados == 0:
                    bloco = bytes(x ^ 0xFF for x in bloco[:64]) + bloco[64:]
                if corte is not None and enviados + len(bloco) > corte:
                    bloco = bloco[: max(0, corte - enviados)]
                    try:
                        self.wfile.write(bloco)
                        self.wfile.flush()
                    except OSError:
                        pass
                    print(f"CORTE {self.path} depois de {enviados + len(bloco)} bytes", flush=True)
                    self.close_connection = True
                    self.connection.shutdown(2)
                    return
                try:
                    self.wfile.write(bloco)
                except OSError:
                    return
                enviados += len(bloco)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--pasta", required=True)
    ap.add_argument("--porta", type=int, default=8791)
    ap.add_argument("--cortar", action="append", default=[])
    ap.add_argument("--corromper", action="append", default=[])
    ap.add_argument("--sumir", action="append", default=[])
    a = ap.parse_args()
    for c in a.cortar:
        t, _, b = c.rpartition("=")
        FALHAS["cortar"][t] = int(b)
    FALHAS["corromper"].update(a.corromper)
    FALHAS["sumir"].update(a.sumir)
    h = functools.partial(Manipulador, directory=a.pasta)
    srv = http.server.ThreadingHTTPServer(("127.0.0.1", a.porta), h)
    print(f"PRONTO http://127.0.0.1:{a.porta} servindo {a.pasta}", flush=True)
    try:
        srv.serve_forever()
    except KeyboardInterrupt:
        pass


if __name__ == "__main__":
    sys.exit(main())
