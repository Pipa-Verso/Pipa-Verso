# Item 9: roda tools/malha/cidade_viaria.py (o arquivo indicado) com as SAÍDAS desviadas para saida/<rotulo>/ (malha.json,
# degraus.json, trafego_rede.json do jogo NÃO são tocados). Uso: python rodar_gerador.py <gerador.py> <rotulo>
import os, sys, runpy
AQUI = os.path.dirname(os.path.abspath(__file__))
src_path = os.path.abspath(sys.argv[1]); rot = sys.argv[2]
OUT = os.path.join(AQUI, "saida", rot); os.makedirs(os.path.join(OUT, "unity"), exist_ok=True)
REAL = r"D:\Pipa Verse\Pipa-Verse\tools\malha\cidade_viaria.py"
src = open(src_path, encoding="utf-8").read()
for a in ('os.path.join(PASTA, "malha.json"), "w"', 'os.path.join(PASTA, "degraus.json"), "w"', 'os.path.join(PASTA, "unity", "trafego_rede.json"), "w"'):
    assert a in src, a
    src = src.replace(a, a.replace("os.path.join(PASTA,", "os.path.join(%r," % OUT))
sys.path.insert(0, os.path.dirname(REAL)); os.chdir(os.path.dirname(REAL))
g = {"__file__": REAL, "__name__": "__main__"}
try: exec(compile(src, REAL, "exec"), g)
except SystemExit as e: print("GERADOR SAIU COM ERRO (auditor):", e.code); g["_saiu"] = e.code
if "marcas_b" not in g: raise SystemExit("gerador parou antes das marcas")
import pickle
from shapely import wkb
pickle.dump({"marcas_b": wkb.dumps(g["marcas_b"]), "marcas_a": wkb.dumps(g["marcas_a"]), "FTP_POL": [wkb.dumps(p) for p in g["FTP_POL"]],
             "FTPS": g["FTPS"], "ZONAS_FTP": [wkb.dumps(p) for p in g["ZONAS_FTP"]], "zebras": [wkb.dumps(p) for p in g["zebras"]],
             "retencao": [wkb.dumps(p) for p in g["retencao"]], "SINAIS": g["SINAIS"], "LOG_FTP": g.get("LOG_FTP", [])},
            open(os.path.join(OUT, "geo.pkl"), "wb"))
if "--diag" in sys.argv:
    sys.path.insert(0, AQUI); import diag; diag.diag(g)
if "--montar" in sys.argv:
    sys.path.insert(0, AQUI); import montar; montar.montar(g, OUT)
print("OK ->", OUT)
