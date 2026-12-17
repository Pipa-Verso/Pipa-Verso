# T6: catalogo.json = o atual byte a byte + as 15 entradas no fim (mesmo formato: CRLF, recuo de 1 espaço). Saída novos/catalogo.json.
import json, os, sys
aqui = os.path.dirname(os.path.abspath(__file__))
orig = open(os.path.join(aqui, "antes", "catalogo.json"), "rb").read()
novas = json.load(open(os.path.join(aqui, "novos_v2", "entradas_novas.json"), encoding="utf-8"))
fim = b"\r\n  }\r\n ]\r\n}"
assert orig.endswith(fim)
blocos = []
for e in novas:
    txt = json.dumps(e, ensure_ascii=False, indent=1)            # {\n "id": ...\n}
    linhas = ["  " + l if i in (0, len(txt.splitlines()) - 1) else "  " + l for i, l in enumerate(txt.splitlines())]
    blocos.append("\r\n".join(linhas))
saida = orig[:-len(fim)] + b"\r\n  },\r\n" + ",\r\n".join(blocos).encode("utf-8") + b"\r\n ]\r\n}"
a = json.loads(orig.decode("utf-8")); b = json.loads(saida.decode("utf-8"))
assert b["pipas"][:len(a["pipas"])] == a["pipas"] and b["pipas"][len(a["pipas"]):] == novas
assert len({p["id"] for p in b["pipas"]}) == len(b["pipas"])
open(os.path.join(aqui, "novos_v2", "catalogo.json"), "wb").write(saida)
print(len(a["pipas"]), "->", len(b["pipas"]))
