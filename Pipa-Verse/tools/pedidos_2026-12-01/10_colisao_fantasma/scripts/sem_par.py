import sys, base, numpy as np, collections, importlib
base.carregar(sys.argv[1]); from base import *
nomes = collections.defaultdict(list)
for gid, g in GO.items():
    tid = GO2TR.get(gid)
    if tid: nomes[g["nome"]].append((np.array(mundo(tid)[0]), ativo_hier(tid), caminho(tid)))
importlib.reload(base); base.carregar(sys.argv[2]); from base import *
for c in COL:
    gid = c["go"]; tid = GO2TR.get(gid)
    if not tid or c["en"] == "0" or c["trig"] == "1": continue
    n = GO[gid]["nome"]
    if not n.endswith("_colisor") or not ativo_hier(tid): continue
    p = np.array(mundo(tid)[0]); b = n[:-8]
    if not any(np.linalg.norm(f[0]-p) < 0.06 for f in nomes.get(b, [])):
        fs = nomes.get(b, [])
        print(caminho(tid), "pos", np.round(p,2), "| na fonte:", [(np.round(f[0],2), f[1]) for f in fs][:3])
