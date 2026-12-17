# I07 — numa caixa (x0 x1 z0 z1): células de 0,25 m onde o remendo fica coplanar/saliente sobre um piso, com o objeto do piso
import sys, os, re, glob, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(AQUI, "..", "i07_calcada")); sys.path.insert(0, AQUI)
import conferir_remendo as C
from analisar import tris_sub
x0, x1, z0, z1 = map(float, sys.argv[1:5])
def cam(rp): return os.path.join(C.AQUI, "novos", C.arqs[rp]["novo"]) if rp in C.arqs else os.path.join(C.G.UNITY, rp)
pre_rp = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset"
m = C.G.ler(cam(pre_rp)); P = m["pos"].astype(float); H = {}; Hk = {}
for k in range(len(m["subs"])):
    t = C.cima(P, tris_sub(m, k))
    if len(t):
        c = t.mean(1); s = (c[:, 0] > x0) & (c[:, 0] < x1) & (c[:, 2] > z0) & (c[:, 2] < z1)
        if s.any():
            h0 = {}; C.raster(t[s], h0, "pre")
            for kk, v in h0.items():
                if kk not in H or v > H[kk]: H[kk] = v; Hk[kk] = k
pats = ["Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcadas_t18.asset"] + [os.path.relpath(p, C.G.UNITY).replace("\\", "/") for p in glob.glob(os.path.join(C.G.UNITY, "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_*.asset"))] + [os.path.relpath(p, C.G.UNITY).replace("\\", "/") for p in glob.glob(os.path.join(C.G.UNITY, "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/**/*.asset"), recursive=True) if not any(x in p for x in ("Preenchimento_frestas", "Calcadas", "Chao_grama", "Sinalizacao", "LN_R1_Q", "Asfalto"))]
for rp in pats:
    meta = os.path.join(C.G.UNITY, rp) + ".meta"
    if not os.path.exists(meta): continue
    guid = re.search(r"guid: (\w+)", open(meta, encoding="utf-8").read(300)).group(1)
    for g, fid in C.gmap.get(guid, []):
        if g not in C.G.go_tr or C.G.GO.get(g, {}).get("ativo") == "0": continue
        P0, R, S0 = C.mundo(C.G.go_tr[g])
        try: mm, _ = C.G.ler_doc(cam(rp), fid)
        except Exception: continue
        if mm["nv"] == 0: continue
        Pm = mm["pos"].astype(float) * np.array(S0) + np.array(P0)
        for k in range(len(mm["subs"])):
            t = C.cima(Pm, tris_sub(mm, k))
            if not len(t): continue
            c = t.mean(1); s = (c[:, 0] > x0 - 5) & (c[:, 0] < x1 + 5) & (c[:, 2] > z0 - 5) & (c[:, 2] < z1 + 5)
            if not s.any(): continue
            hits = []; C.raster(t[s], H, hits)
            for key, y in hits:
                d = H[key] - y
                if abs(d) <= 0.005 or 0.005 < d <= 0.12: print((key[0] * .25, key[1] * .25), "remendo sub%d %.4f" % (Hk[key], H[key]), "piso %.4f" % y, C.G.GO[g]["nome"], k)
