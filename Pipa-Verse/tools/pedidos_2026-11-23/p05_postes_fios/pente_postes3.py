# P05 pente fino: TODO poste/luminária LIGADO da cidade (cenas de setor de hoje) — pé da malha x chão exato (colisor) e superfície da rua.
import json, pickle, numpy as np, re, collections
from asset_mesh import biblioteca
src = open("plano2.py", encoding="utf-8").read(); ini = src.index("so = {}; exec("); fim = src.index("rt = json.load(")
ns = {"np": np, "json": json}; exec("import numpy as np\n" + src[ini:fim], ns); chao_y = ns["chao_y"]
exec(open("chao2.py", encoding="utf-8").read(), ns); chao_y2 = ns["chao_y2"]
cs = {}; exec(open("calcada_perto.py", encoding="utf-8").read().split("res = []")[0], cs)
def sup(x, z):
    S = cs["SET"]; return cs["superf"](x, z, S + f"Perto_{int(np.floor(x/50))}_{int(np.floor(z/50))}.unity") | cs["superf"](x, z, S + "../ReeloCity.unity")
t = pickle.load(open("setores_rede.pkl", "rb")); mp = pickle.load(open("guid_map.pkl", "rb")); L = {}
raizes = {}
for o in t:
    if not o["cena"].startswith(("Perto", "ReeloCity")) or not o["raiz_poste"] or o["raiz_fio"] or o["raiz_poste"].endswith("_colisor"): continue
    k = o["raiz_poste"] + "@" + o["cena"]; r = raizes.setdefault(k, {"nome": o["raiz_poste"], "cena": o["cena"], "ativo": True, "pts": []})
    if o["nome"] == o["raiz_poste"]: r["ativo"] = o["ativo"]; r["o"] = o["W"][:3, 3]
    if o["malha"] and o["ativo"] and "LOD1" not in o["nome"]:
        p = mp[o["malha"][1]]
        if p not in L: L[p] = biblioteca(p)
        e = L[p].get(o["malha"][0]) or (list(L[p].values())[0] if len(L[p]) == 1 else None)
        if e: r["pts"].append(e[1] @ o["W"][:3, :3].T + o["W"][:3, 3])
sus = {(x['poste'], x['cena']) for x in json.load(open('pente_postes2.json')) if x['dif_cm'] is not None and (x['dif_cm'] > 1 or x['dif_cm'] < -5)}
res = []
for k, r in raizes.items():
    if (r['nome'], r['cena']) not in sus: continue
    if not r["ativo"] or not r["pts"] or "o" not in r: continue
    W = np.vstack(r["pts"])
    if np.ptp(W[:, 1]) < 1.5 and np.ptp(W[:, [0, 2]], 0).max() > 3: continue   # peça deitada (fio/braço), não é poste
    y0 = W[:, 1].min(); base = W[W[:, 1] < y0 + 0.05]; c = base[:, [0, 2]].mean(0)
    yc, nc = chao_y2(c[0], c[1], y0 + 0.6)
    s = sup(c[0], c[1]); rua = "Asfalto" in s and "Calcadas" not in s
    res.append(dict(poste=r["nome"], cena=r["cena"], pe=[round(float(c[0]), 2), round(float(y0), 3), round(float(c[1]), 2)], chao=None if yc is None else round(yc, 3), chao_nome=nc,
                    dif_cm=None if yc is None else round((y0 - yc) * 100, 1), no_asfalto=rua, sup=sorted(s)))
json.dump(res, open("pente_postes3.json", "w"), indent=0)
d = [x for x in res if x["dif_cm"] is not None]
print("postes ligados conferidos:", len(res), "| sem chão achado:", sum(1 for x in res if x["dif_cm"] is None))
print("no ar > 1 cm:", sum(1 for x in d if x["dif_cm"] > 1), "| enterrado > 5 cm:", sum(1 for x in d if x["dif_cm"] < -5), "| em cima do asfalto da rua:", sum(1 for x in res if x["no_asfalto"]))
for x in sorted(d, key=lambda x: -x["dif_cm"])[:25]:
    if x["dif_cm"] > 1: print("  NO AR", x["poste"], x["cena"], x["pe"], "chão", x["chao"], x["chao_nome"], x["dif_cm"], "cm")
for x in res:
    if x["no_asfalto"]: print("  ASFALTO", x["poste"], x["cena"], x["pe"], x["sup"])
