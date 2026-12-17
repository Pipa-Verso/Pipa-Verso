# L02: levanta TODOS os postes (energia e luz) da cena fonte ReeloCity.unity pelo disco e acha duplicados (< 3 m e < 5 m).
# Fontes: cena02.pkl (GameObjects da cena) + setores_rede.pkl do P05 (posição dos 857 Poste_RE dentro do RE_Postes.glb).
import pickle, re, json, collections, numpy as np
from scipy.spatial import cKDTree
from base02 import *
SR = pickle.load(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/setores_rede.pkl", "rb"))
P = []   # (nome, classe, x, z, y, caminho, ativo)
def classe(n, c):
    if re.match(r"Poste_RE_\d{4}$", n): return "RE_I08c" if int(n[-4:]) >= 900 else "RE"
    if n.startswith("PosteEnergia_LN"): return "LN_I08c" if int(n.split("_")[-1]) >= 100 else "LN_antiga"
    if "Bairro_Vila/Vila_Rua" in c and re.match(r"Poste_\d+(\.\d+)?$", n): return "Vila_antiga"
    return "luz"
ok = re.compile(r"^(Poste|PosteEnergia|OF_poste|Praca_redonda_poste)")
fora = re.compile(r"_colisor$|_Liso$|^Postes_ornamentais$|^PosteRE_|^Poste_RE_\d{4}_")
for ti in list(trs):
    n = nome_go(ti)
    if not ok.match(n) or fora.search(n): continue
    c = caminho(ti)
    if "Barbearia" in c or "Interiores" in c: continue
    W = mundo(ti); P.append([n, classe(n, c), W[0, 3], W[2, 3], W[1, 3], c, ativo(ti)])
for o in SR:
    if o["cena"].startswith("Perto") and re.match(r"^Poste_RE_\d{4}$", o["nome"]):
        W = o["W"]; P.append([o["nome"], "RE", W[0, 3], W[2, 3], W[1, 3], "ReeloCityBairros/RedeEletrica/RE_Postes/" + o["nome"] + " (glb)", True])
del SR
P = [p for p in P if p[6]]
cnt = collections.Counter(p[1] for p in P)
out = open("levantar.txt", "w", encoding="utf-8")
def w(*a): print(*a); print(*a, file=out)
w("POSTES ATIVOS NA CENA FONTE (disco, 30/11 14:19, md5 b179646b…):", dict(cnt), "total", len(P))
grp = collections.Counter((p[1], re.sub(r"/[^/]*$", "", p[5].replace(" (glb)", ""))) for p in P)
for (k, c), v in sorted(grp.items()): w(f"  {k:12s} {v:4d}  {c}")
XY = np.array([[p[2], p[3]] for p in P]); kd = cKDTree(XY)
ENE = {"RE", "RE_I08c", "LN_antiga", "LN_I08c", "Vila_antiga"}
for R in (3.0, 5.0):
    pares = sorted(kd.query_pairs(R))
    c = collections.Counter(tuple(sorted((P[a][1], P[b][1]))) for a, b in pares)
    w(f"\nPARES de postes a < {R} m (centro a centro, planta x/z): {len(pares)}")
    for k, v in c.most_common(): w(f"  {v:4d}  {k[0]} x {k[1]}")
json.dump([dict(nome=p[0], classe=p[1], x=round(p[2], 3), z=round(p[3], 3), y=round(p[4], 3), caminho=p[5]) for p in P],
          open("postes.json", "w", encoding="utf-8"), ensure_ascii=False, indent=0)
out.close()
