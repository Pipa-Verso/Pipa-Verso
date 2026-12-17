"""Servidor simulado da conta (imita o Nakama + rotas do beta de tools/online/CONTRATO_BETA.md).

Erros no formato real do servidor: envelope do Nakama {"code","error","message"} com o
{"erro","mensagem"} do Pipa Verso como TEXTO JSON dentro de "message".

Serve só para testar o launcher enquanto as rotas reais não estão no servidor.
Contas de teste (nada real):
  beta@teste.local       / senha-teste-123   e-mail confirmado, ainda SEM beta
  jogador@teste.local    / senha-teste-123   e-mail confirmado, COM beta
  semconfirmar@teste.local / senha-teste-123 e-mail NÃO confirmado
  revogada@teste.local   / senha-teste-123   tirada do beta (beta_ativar → conta_revogada)
Códigos: PV-7KQM-H4TZ válido · PV-USAD-OXXX já usado · PV-FECH-ADOS com beta fechado ·
qualquer outro é inválido; 5 erros por conta → tentativas_esgotadas.

  python servidor_simulado.py --porta 8790 [--versao-minima 0.2.0]
Modo de teste do launcher: PV_LAUNCHER_SERVIDOR=http://127.0.0.1:8790
"""
from __future__ import annotations

import argparse
import base64
import json
import secrets
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlparse

SENHA = "senha-teste-123"
CONTAS = {
    "beta@teste.local": {"apelido": "Testador", "confirmado": True, "beta": False, "erros": 0},
    "jogador@teste.local": {"apelido": "Pipeiro", "confirmado": True, "beta": True, "erros": 0},
    "semconfirmar@teste.local": {"apelido": "Novato", "confirmado": False, "beta": False, "erros": 0},
    "revogada@teste.local": {"apelido": "Revogado", "confirmado": True, "beta": False, "erros": 0, "revogada": True},
}
CODIGOS_USADOS = {"PV-USAD-OXXX"}
TOKENS: dict[str, str] = {}     # token -> email
REFRESH: dict[str, str] = {}
BILHETES: dict[str, tuple[str, float]] = {}
VERSAO_MINIMA = ""
BETA_ABERTO = True


def b64(d: bytes) -> str:
    return base64.urlsafe_b64encode(d).decode().rstrip("=")


def jwt(email: str, validade: int) -> str:
    cab = b64(json.dumps({"alg": "HS256", "typ": "JWT"}).encode())
    corpo = b64(json.dumps({"uid": email, "exp": int(time.time()) + validade}).encode())
    return f"{cab}.{corpo}.{b64(secrets.token_bytes(16))}"


def sessao(email: str) -> dict:
    t, r = jwt(email, 3600), jwt(email, 86400 * 7)
    TOKENS[t] = email
    REFRESH[r] = email
    return {"created": False, "token": t, "refresh_token": r}


ERROS = {
    "email_nao_confirmado": "Confirme seu e-mail antes de entrar.",
    "codigo_invalido": "Esse código não existe. Confira as letras e tente de novo.",
    "codigo_usado": "Esse código já foi usado por outra conta.",
    "tentativas_esgotadas": "Muitas tentativas erradas. Espere uma hora e tente de novo.",
    "beta_fechado": "O beta está fechado agora.",
    "sem_beta": "Sua conta ainda não tem o código do beta.",
    "bilhete_invalido": "Bilhete vencido ou já usado.",
    "credenciais_invalidas": "E-mail ou senha incorretos.",
    "conta_revogada": "Esta conta foi tirada do beta.",
}


class H(BaseHTTPRequestHandler):
    def log_message(self, fmt, *a):
        print("SIMULADO", self.command, self.path, flush=True)

    def responder(self, status: int, obj) -> None:
        d = json.dumps(obj, ensure_ascii=False).encode()
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(d)))
        self.end_headers()
        self.wfile.write(d)

    def erro(self, slug: str, status: int = 400) -> None:
        code = {400: 3, 403: 7, 429: 8}.get(status, 13)
        interno = json.dumps({"erro": slug, "mensagem": ERROS.get(slug, slug)}, ensure_ascii=False)
        self.responder(status, {"code": code, "error": interno, "message": interno})

    def corpo(self):
        n = int(self.headers.get("Content-Length") or 0)
        try:
            return json.loads(self.rfile.read(n) or b"{}")
        except json.JSONDecodeError:
            return {}

    def do_GET(self):
        if self.path.startswith("/healthcheck"):
            return self.responder(200, {})
        self.responder(404, {"error": "not found", "code": 5})

    def do_POST(self):
        u = urlparse(self.path)
        c = self.corpo()
        auth = self.headers.get("Authorization", "")
        if u.path == "/v2/account/authenticate/email":
            if not auth.startswith("Basic "):
                return self.responder(401, {"error": "Server key invalid", "code": 16, "message": "Server key invalid"})
            email = str(c.get("email", "")).lower()
            conta = CONTAS.get(email)
            if "create=true" in (u.query or ""):
                return self.erro("cadastro_pelo_site", 403)
            if not conta or c.get("password") != SENHA:
                return self.erro("credenciais_invalidas", 400)
            if not conta["confirmado"]:
                return self.erro("email_nao_confirmado", 403)
            return self.responder(200, sessao(email))
        if u.path == "/v2/account/session/refresh":
            email = REFRESH.get(c.get("token", ""))
            if not email:
                return self.responder(401, {"error": "Refresh token invalid", "code": 16, "message": "Refresh token invalid"})
            return self.responder(200, sessao(email))
        if u.path == "/publico/bilhete_trocar":
            b = BILHETES.pop(c.get("bilhete", ""), None)
            if not b or b[1] < time.time():
                return self.erro("bilhete_invalido", 401)
            s = sessao(b[0])
            s["expira"] = int(time.time()) + 7200
            return self.responder(200, s)
        if u.path.startswith("/v2/rpc/"):
            if not auth.startswith("Bearer ") or auth[7:] not in TOKENS:
                return self.responder(401, {"error": "Auth token invalid", "code": 16, "message": "Auth token invalid"})
            email = TOKENS[auth[7:]]
            conta = CONTAS[email]
            nome = u.path[len("/v2/rpc/"):]
            if nome == "conta_situacao":
                return self.responder(200, {"apelido": conta["apelido"], "email_confirmado": conta["confirmado"],
                                            "beta": conta["beta"], "versao_minima": VERSAO_MINIMA,
                                            "beta_aberto": BETA_ABERTO})
            if nome == "beta_ativar":
                if conta["erros"] >= 5:
                    return self.erro("tentativas_esgotadas", 429)
                if conta.get("revogada"):
                    return self.erro("conta_revogada", 403)
                cod = str(c.get("codigo", "")).upper()
                if cod == "PV-FECH-ADOS":
                    return self.erro("beta_fechado", 403)
                if cod in CODIGOS_USADOS:
                    conta["erros"] += 1
                    return self.erro("codigo_usado")
                if cod != "PV-7KQM-H4TZ":
                    conta["erros"] += 1
                    return self.erro("codigo_invalido")
                conta["beta"] = True
                CODIGOS_USADOS.add(cod)
                return self.responder(200, {"ok": True})
            if nome == "launcher_bilhete":
                if not conta["beta"]:
                    return self.erro("sem_beta", 403)
                b = secrets.token_urlsafe(24)
                BILHETES[b] = (email, time.time() + 60)
                return self.responder(200, {"bilhete": b, "expira_em_s": 60})
            return self.responder(404, {"error": "rpc não existe", "code": 5})
        self.responder(404, {"error": "not found", "code": 5})


def main():
    global VERSAO_MINIMA, BETA_ABERTO
    ap = argparse.ArgumentParser()
    ap.add_argument("--porta", type=int, default=8790)
    ap.add_argument("--versao-minima", default="")
    ap.add_argument("--beta-fechado", action="store_true")
    a = ap.parse_args()
    VERSAO_MINIMA = a.versao_minima
    BETA_ABERTO = not a.beta_fechado
    srv = ThreadingHTTPServer(("127.0.0.1", a.porta), H)
    print(f"PRONTO servidor simulado em http://127.0.0.1:{a.porta}", flush=True)
    srv.serve_forever()


if __name__ == "__main__":
    main()
