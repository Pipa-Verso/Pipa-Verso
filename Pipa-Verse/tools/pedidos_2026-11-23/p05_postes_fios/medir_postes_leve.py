# 26/11: medida LEVE (só os objetos de 2 postes, pkl de 4 MB) — pontas dos cabos × cruzeta de cima × malha do poste, estado aplicado
import pickle, sys, numpy as np
from asset_mesh import biblioteca_tri, dist_ponto_tri
from base_glb import pontas
from cruzeta import cruzeta
mp = pickle.load(open("guid_map.pkl", "rb")); t = pickle.load(open("setores_rede.pkl", "rb")); libc = {}
def malha(ref):
    fid, guid = ref; p = mp[guid]
    if p not in libc: libc[p] = biblioteca_tri(p)
    lib = libc[p]; return lib.get(fid) or (list(lib.values())[0] if len(lib) == 1 else (None, None, None))
lin = []; focos = {}   # 26/11: foco das fotos = ponta REAL (disco) do 1º fio da rede de cada poste
for pn in sys.argv[1:]:
    for cena in sorted({o["cena"] for o in t if o["raiz_poste"] == pn}):
        v = {"partes": []}; W = None
        for o in t:
            if o["raiz_poste"] == pn and o["cena"] == cena and not o["raiz_fio"]:
                if o["nome"] == pn: W = o["W"]
                if o["malha"]:
                    nm, P, T = malha(o["malha"])
                    if P is not None and len(T): v["partes"].append((nm, P @ o["W"][:3, :3].T + o["W"][:3, 3], T))
        if W is None or not v["partes"]: continue
        v["o"] = W[:3, 3]; v["W"] = W
        g = cruzeta(v); Wv = np.vstack([P for _, P, _ in v["partes"]]); topo_poste = Wv[:, 1].max() - v["o"][1]
        lin.append(f"{pn} ({cena}): cruzeta {g['yc']:.2f} m (face de cima {g['topo']:.2f} m) | topo do poste {topo_poste:.2f} m")
        tris = [P[T] for _, P, T in v["partes"]]
        for o in t:
            if not o["raiz_fio"] or not o["malha"] or o["nome"] != o["raiz_fio"] or not o["ativo"]: continue
            if pn.split("_")[-1] not in o["nome"].split("_")[1:]: continue
            nm, P, T = malha(o["malha"]);
            if P is None: continue
            Pw = P @ o["W"][:3, :3].T + o["W"][:3, 3]
            for e in pontas(Pw)[:2]:
                if np.hypot(*(e - v["o"])[[0, 2]]) > 1.5: continue
                d = min(float(np.min(dist_ponto_tri(e, TT[:, 0], TT[:, 1], TT[:, 2]))) for TT in tris)
                dy = e[1] - v["o"][1]
                if o["nome"].startswith("Fios_") and not o["nome"].endswith("_medio") and pn not in focos:
                    pa, pb, _ = pontas(Pw); outra = pb if np.allclose(e, pa) else pa
                    focos[pn] = {"poste": pn, "cabo": o["nome"], "pe": [float(x) for x in v["o"]], "foco": [float(x) for x in e], "outra": [float(x) for x in outra]}
                lin.append(f"   {o['nome']:<22} [{o['cena']}] ponta a {dy:.2f} m do pé = {100*(dy-g['topo']):+.1f} cm da face de cima da cruzeta | {100*(dy-topo_poste):+.1f} cm do topo do poste | {100*d:.1f} cm da malha do poste")
import json; json.dump(list(focos.values()), open("medidas/focos_fotos.json", "w", encoding="utf-8"), indent=1)
open("medidas/postes_33_27_pontas.txt", "w", encoding="utf-8").write("\n".join(lin) + "\n"); print("\n".join(lin))
