"""Chamadas à API do ElevenLabs (15/10/2026). A chave fica em chave.txt, ao lado deste arquivo (não versionar)."""
import json, os, urllib.request, urllib.error

AQUI = os.path.dirname(os.path.abspath(__file__))
BASE = "https://api.elevenlabs.io"


def chave():
    return open(os.path.join(AQUI, "chave.txt"), encoding="utf-8").read().strip()


def pedir(metodo, caminho, corpo=None, bruto=False):
    """Faz a chamada; devolve (status, dados). dados = bytes se bruto, senão JSON."""
    dados = json.dumps(corpo, ensure_ascii=False).encode("utf-8") if corpo is not None else None
    req = urllib.request.Request(BASE + caminho, data=dados, method=metodo,
                                 headers={"xi-api-key": chave(), "Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=120) as r:
            b = r.read()
            return r.status, (b if bruto else json.loads(b or b"{}"))
    except urllib.error.HTTPError as e:
        b = e.read()
        try:
            return e.code, json.loads(b)
        except Exception:
            return e.code, {"erro": b.decode("utf-8", "replace")}


def creditos():
    s, d = pedir("GET", "/v1/user/subscription")
    return d.get("character_count", 0), d.get("character_limit", 0)


def falar(voz, texto, modelo, saida, ajustes=None):
    """Gera o mp3 da fala. Devolve (ok, erro)."""
    corpo = {"text": texto, "model_id": modelo, "language_code": "pt"}
    if ajustes:
        corpo["voice_settings"] = ajustes
    s, d = pedir("POST", f"/v1/text-to-speech/{voz}?output_format=mp3_44100_128", corpo, bruto=True)
    if s != 200:
        return False, d if isinstance(d, dict) else d[:300]
    with open(saida, "wb") as f:
        f.write(d)
    return True, None
