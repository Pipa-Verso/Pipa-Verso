# Quanto da área sobreposta (res_mundo.json) fica resolvida pela decisao.json, por objeto do escopo.
import json, re
from collections import defaultdict
r = json.load(open("res_mundo.json", encoding="utf-8")); info = r["info"]; d = json.load(open("decisao.json", encoding="utf-8"))
ESCOPO = re.compile(r"/Bairro_Vila/Vila_Casas/|/Bairro_LajeNova/(Predio_|Ponte|Passarela|Escada|Patamar|Laje_Principal)|/Vila_Mapa_EscadasLaje/|/CasasNovas/"); FORA_ESC = re.compile(r"Guarda_corpos")
sai = set()
for k, v in d["sai"].items():
    for s, t in v["faces"]: sai.add((int(k), s, t))
res = defaultdict(float); fica = defaultdict(float)
for p in r["pares"]:
    A = (p["a"], p["sa"], p["ta"]); B = (p["b"], p["sb"], p["tb"])
    e = [x for x in (p["a"], p["b"]) if ESCOPO.search(info[x]["caminho"]) and not FORA_ESC.search(info[x]["caminho"])]
    if not e: continue
    chave = " X ".join(sorted({info[p["a"]]["caminho"].rsplit("/", 1)[1], info[p["b"]]["caminho"].rsplit("/", 1)[1]}))
    if A in sai or B in sai: res["total"] += p["area"]
    else: fica[chave] += p["area"]; res["fica"] += p["area"]
print({k: round(v, 2) for k, v in res.items()})
for k, v in sorted(fica.items(), key=lambda x: -x[1])[:40]: print(f"  {v:8.2f} m2  {k}")
