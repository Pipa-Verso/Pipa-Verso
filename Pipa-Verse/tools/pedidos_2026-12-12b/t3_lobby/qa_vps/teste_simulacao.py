"""Testes locais em loopback, sem contas, Nakama ou credenciais reais."""
import hashlib
import hmac
import http.client
import json
import math
import threading
import time
import unittest
from concurrent.futures import ThreadPoolExecutor
from http.server import ThreadingHTTPServer

import simulacao as sim

CHAVE = "chave-ficticia-de-teste"


def bilhete(uid, cidade="qa-contrato", faixa="18mais", exp=None, chave=CHAVE):
    corpo = f"{uid}|{cidade}|{faixa}|{exp or int(time.time())+60}"
    sig = hmac.new(chave.encode(), corpo.encode(), hashlib.sha256).hexdigest()
    return f"Bearer {corpo}|{sig}"


class Teste(unittest.TestCase):
    def setUp(self):
        self.eventos = []
        self.perder = False
        self.srv = ThreadingHTTPServer(("127.0.0.1", 0), sim.Handler)
        self.srv.cidade = sim.Cidade(("A", "B"), CHAVE, self.rpc)
        t = threading.Thread(target=self.srv.serve_forever, args=(.01,))
        t.start()
        self.addCleanup(self.srv.server_close)
        self.addCleanup(t.join)
        self.addCleanup(self.srv.shutdown)

    def rpc(self, token, op, p):
        self.eventos.append((token, op, p))
        if self.perder:
            self.perder = False
            raise TimeoutError()
        return dict(p, revisao=p["revisao"]+1,
                    fase="controlada" if p["tipo"] == "inicio" else "solta")

    def post(self, uid, seq, direcao=0, puxar=False, recolher=False,
             status=200, auth=None, raw=None, **extra):
        body = raw or json.dumps(dict(seq=seq, direcao=direcao, puxar=puxar,
                                      recolher=recolher, **extra))
        c = http.client.HTTPConnection(*self.srv.server_address, timeout=3)
        try:
            c.request("POST", "/passo", body, {"Content-Type": "application/json",
                                               "Authorization": auth or bilhete(uid)})
            r = c.getresponse()
            data = json.loads(r.read())
            self.assertEqual(r.status, status)
            if status != 200:
                self.assertEqual(data, {})
            return data
        finally:
            c.close()

    def par(self):
        self.post("A", 1)
        return self.post("B", 1)

    def test_ensaio(self):
        s = self.par()
        self.assertEqual(set(s), {"tick", "cortes", "recortes", "pipas"})
        self.assertEqual(s["tick"], 2)
        self.assertEqual([p["mao"] for p in s["pipas"]], [[773,1,36], [777,1,36]])
        s = self.post("B", 2, -1, True)
        self.assertEqual(s["pipas"][0]["linhaMm"], 5000)
        self.assertEqual(s["cortes"], 1)
        self.assertEqual(self.post("B", 3, -.75, True)["recortes"], 0)
        self.post("B", 4, -1, True, True)
        s = self.post("B", 5, -.75, True)
        self.assertEqual((s["tick"], s["cortes"], s["recortes"]), (6,1,1))
        a, b = s["pipas"]
        self.assertEqual((a["fase"], a["linhaMm"], b["fase"]), ("solta",3333,"controlada"))
        for p in (a,b):
            self.assertEqual(set(p), {"id","mao","ponta","linhaMm","fase"})
            self.assertEqual(round(math.dist(p["mao"], p["ponta"])*1000), p["linhaMm"])
        self.assertEqual(self.post("A", 2, 1, True)["pipas"], s["pipas"])
        for token, op, p in self.eventos:
            self.assertEqual((token, op), ("", "servidor_fatear_evento"))
            self.assertEqual((p["cidade"],p["salaId"],p["segredo"]), ("qa-contrato","publica:01",CHAVE))
        eventos = [p for _,_,p in self.eventos]
        self.assertEqual([(p["tipo"],p["ator"],p["revisao"],p["ordem"]) for p in eventos],
                         [("inicio","A",0,1),("inicio","B",0,2),("corte","B",1,3),("fatear","B",2,6)])
        self.assertEqual(eventos[0]["participantes"], ["A","B"])
        self.assertNotIn("participantes", eventos[2])
        self.assertNotEqual(eventos[0]["vooId"], eventos[1]["vooId"])
        self.assertEqual(eventos[0]["vooId"], eventos[2]["vooId"])
        self.assertEqual(eventos[0]["vooId"], eventos[3]["vooId"])

    def test_contato_e_puxe(self):
        self.post("A", 1)
        self.assertEqual(self.post("A", 2, 1, True)["cortes"], 0)
        self.post("B", 1)
        self.assertEqual(self.post("A", 3, .1, True)["cortes"], 0)
        self.assertEqual(self.post("A", 4, 1)["cortes"], 0)
        self.assertEqual(self.post("A", 5, 1, True)["cortes"], 0)
        self.post("A", 6)
        self.assertEqual(self.post("A", 7, 1, True)["pipas"][1]["linhaMm"], 5000)

    def test_segmento_ja_removido(self):
        self.par()
        s = self.post("B", 2, -.75, True)
        self.assertEqual(s["pipas"][0]["linhaMm"], 3333)
        self.post("B", 3)
        # O cruzamento a 5 m está na parte descartada pelo corte a 6,667 m.
        s = self.post("B", 4, -1, True)
        self.assertEqual(s["recortes"], 0)
        self.assertEqual(len(self.eventos), 3)
        s = self.post("B", 5, -.625, True)
        self.assertEqual(s["pipas"][0]["linhaMm"], 2000)
        self.assertEqual(s["recortes"], 1)

    def test_bilhetes(self):
        for auth in ("Bearer invalido", bilhete("A", exp=1), bilhete("A", chave="errada"),
                     bilhete("A", cidade="outra"), bilhete("A", faixa="outra"),
                     bilhete("A").replace("Bearer", "Basic")):
            self.post("A", 1, auth=auth, status=401)
        self.post("C", 1, status=403)
        self.assertFalse(self.eventos)

    def test_entrada(self):
        for extra in (dict(linhaMm=1), dict(id="B"), dict(fase="solta"), dict(puxar=1),
                      dict(recolher=None), dict(direcao=True), dict(direcao=1.01),
                      dict(direcao=float("nan")), dict(direcao=float("inf"))):
            self.post("A", 1, status=400, **extra)
        for raw in ("{}", "[]", "{", '{"seq":1,"seq":1,"direcao":0,"puxar":true,"recolher":false}'):
            self.post("A", 1, raw=raw, status=400)
        self.post("A", True, status=400)
        self.post("A", 2, status=409)
        self.assertFalse(self.eventos)

    def test_retry_rpc(self):
        self.par()
        self.perder = True
        self.post("B", 2, -1, True, status=503)
        self.assertEqual(self.post("A", 1)["cortes"], 0)
        self.post("A", 2, status=503)
        self.post("B", 2, -.75, True, status=503)
        self.assertEqual(self.post("B", 2, -1, True)["cortes"], 1)
        self.assertEqual(self.eventos[-1], self.eventos[-2])

    def test_concorrencia(self):
        self.par()
        with ThreadPoolExecutor(2) as pool:
            a,b = pool.map(lambda _: self.post("B", 2, -1, True), range(2))
        self.assertEqual(a,b)
        self.assertEqual(a["tick"], 3)
        self.assertEqual(len(self.eventos), 3)
        self.post("B", 2, status=409)
        self.post("B", 1, status=409)


if __name__ == "__main__":
    unittest.main()
