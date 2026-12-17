"""Ensaio QA de dois segmentos coplanares. Heartbeat externo em cidade.py."""
import argparse
import copy
import hashlib
import hmac
import json
import math
import re
import secrets
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

CIDADE = "qa-contrato"
SALA = "publica:01"


class Falha(Exception):
    pass


def autenticar(header, chave, ids):
    if not header.startswith("Bearer ") or not header.isascii():
        raise Falha(401)
    partes = header[7:].split("|")
    if len(partes) != 5:
        raise Falha(401)
    uid, cidade, faixa, exp, assinatura = partes
    corpo = "|".join(partes[:4]).encode()
    esperado = hmac.new(chave.encode(), corpo, hashlib.sha256).hexdigest()
    if (not hmac.compare_digest(esperado, assinatura) or cidade != CIDADE
            or faixa != "18mais" or not re.fullmatch(r"[0-9]{1,12}", exp)
            or int(exp) <= time.time()):
        raise Falha(401)
    if uid not in ids:
        raise Falha(403)
    return uid


def campos(pares):
    obj = dict(pares)
    if len(obj) != len(pares):
        raise ValueError()
    return obj


def comando(raw):
    p = json.loads(raw.decode("utf-8"), object_pairs_hook=campos)
    if (type(p) is not dict or set(p) != {"seq", "puxar", "recolher", "direcao"}
            or type(p["seq"]) is not int or not 1 <= p["seq"] <= 2147483647
            or type(p["puxar"]) is not bool or type(p["recolher"]) is not bool
            or type(p["direcao"]) not in (int, float) or not -1 <= p["direcao"] <= 1):
        raise ValueError()
    return p


def pipa(uid, x):
    return dict(id=uid, mao=[x, 1, 36], ponta=[x, 7, 44],
                linhaMm=10000, fase="controlada")


def mover(p, cmd):
    # Plano inclinado com base ortonormal X e (0, .6, .8). Linha de 10 m.
    # Recolher traz a ponta ao eixo neutro para desfazer o cruzamento.
    slope = 0 if cmd["recolher"] else .8 * cmd["direcao"]
    alcance = 10 / math.hypot(1, slope)
    p["ponta"] = [p["mao"][0] + slope * alcance, 1 + .6 * alcance, 36 + .8 * alcance]


def contato(a, b):
    # Interseção no plano XZ (Y é função de Z). Retorna fração em b.
    x, _, z = a["mao"]
    u, _, v = b["mao"]
    dx, dz = a["ponta"][0] - x, a["ponta"][2] - z
    du, dv = b["ponta"][0] - u, b["ponta"][2] - v
    det = dx * dv - dz * du
    if abs(det) < 1e-10:
        return None
    t = ((u-x)*dv - (v-z)*du) / det
    f = ((u-x)*dz - (v-z)*dx) / det
    if -1e-9 <= t <= 1+1e-9 and -1e-9 <= f <= 1+1e-9:
        return min(1., max(0., f))
    return None


class Cidade:
    def __init__(self, ids, chave, rpc):
        if (not chave or len(ids) != 2 or len(set(ids)) != 2
                or not all(re.fullmatch(r"[A-Za-z0-9_-]{1,64}", i) for i in ids)):
            raise ValueError("Informe dois IDs QA distintos e configure a cidade")
        self.ids, self.chave, self.rpc = ids, chave, rpc
        self.lock = threading.Lock()
        self.voos = [secrets.token_hex(12) for _ in ids]
        self.revisoes = [0, 0]
        self.ultimo = {}
        self.pendente = None
        self.em_contato = False
        self.estado = dict(tick=0, pipas=[pipa(ids[0], 773), pipa(ids[1], 777)],
                           cortes=0, recortes=0)

    def evento(self, i, tipo, ator, alvo, tick):
        rev = self.revisoes[i]
        dados = dict(segredo=self.chave, cidade=CIDADE, salaId=SALA,
                     vooId=self.voos[i], eventoId=f"qa_{i}_{rev}", revisao=rev,
                     ordem=tick, tipo=tipo, ator=ator, linhaMm=alvo["linhaMm"],
                     rabiolaMm=1000)
        if tipo == "inicio":
            dados["participantes"] = list(self.ids)
        try:
            e = self.rpc("", "servidor_fatear_evento", dados)
            if (e["revisao"] != rev + 1 or e["fase"] != alvo["fase"]
                    or any(e[k] != dados[k] for k in
                           ("vooId", "eventoId", "ordem", "ator", "tipo", "linhaMm"))):
                raise ValueError()
        except Exception:
            raise Falha(503) from None
        self.revisoes[i] += 1

    def passo(self, header, cmd):
        with self.lock:
            uid = autenticar(header, self.chave, self.ids)
            anterior = self.ultimo.get(uid)
            if cmd == anterior:
                return self.estado
            if cmd["seq"] != (anterior["seq"] + 1 if anterior else 1):
                raise Falha(409)
            # Resposta RPC perdida pode ter sido gravada. Repetir o mesmo recibo.
            if self.pendente and self.pendente != (uid, cmd):
                raise Falha(503)
            novo = copy.deepcopy(self.estado)
            novo["tick"] += 1
            i = self.ids.index(uid)
            a, b = novo["pipas"][i], novo["pipas"][1-i]
            tocando = self.em_contato
            if anterior is None:
                self.pendente = (uid, cmd)
                self.evento(i, "inicio", uid, a, novo["tick"])
            elif len(self.ultimo) == 2 and a["fase"] == "controlada":
                mover(a, cmd)
                f = contato(a, b)
                tocando = f is not None
                if (tocando and not self.em_contato and cmd["puxar"]
                        and not cmd["recolher"] and 0 < f < 1):
                    mm = round((1-f) * math.dist(b["mao"], b["ponta"]) * 1000)
                    if 0 < mm < b["linhaMm"]:
                        corte = b["fase"] == "controlada"
                        b["mao"] = [x + f*(y-x) for x, y in zip(b["mao"], b["ponta"])]
                        b.update(fase="solta", linhaMm=mm)
                        novo["cortes" if corte else "recortes"] += 1
                        self.pendente = (uid, cmd)
                        self.evento(1-i, "corte" if corte else "fatear", uid, b, novo["tick"])
            self.pendente = None
            self.ultimo[uid] = cmd
            self.estado, self.em_contato = novo, tocando
            return novo


class Handler(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def do_POST(self):
        try:
            if self.path != "/passo":
                raise Falha(404)
            if (self.headers.get("Transfer-Encoding") is not None
                    or len(self.headers.get_all("Content-Length", [])) != 1
                    or self.headers.get_content_type() != "application/json"):
                raise Falha(400)
            n = int(self.headers["Content-Length"])
            if not 0 < n <= 1024:
                raise Falha(400)
            auth = self.headers.get_all("Authorization", [])
            if len(auth) != 1:
                raise Falha(401)
            self.connection.settimeout(5)
            raw = self.rfile.read(n)
            if len(raw) != n:
                raise Falha(400)
            resultado = self.server.cidade.passo(auth[0], comando(raw))
            status = 200
        except Falha as exc:
            status, resultado = exc.args[0], {}
        except (ValueError, OSError, RecursionError):
            status, resultado = 400, {}
        out = json.dumps(resultado, separators=(",", ":")).encode()
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(out)))
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(out)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("uid_a")
    parser.add_argument("uid_b")
    args = parser.parse_args()
    import contas

    with ThreadingHTTPServer(("127.0.0.1", 7771), Handler) as srv:
        srv.cidade = Cidade((args.uid_a, args.uid_b), contas.city, contas.rpc)
        srv.serve_forever()
