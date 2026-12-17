import pickle, numpy as np, itertools
from mundo import *
mapa = pickle.load(open("guids.pkl", "rb")); AB = pickle.load(open("aabb.pkl", "rb"))
ROT = [(180,188,24),(562,188,24),(180,70,24),(180,559,20),(562,559,20),(562,-130,20),(-205,188,20),(999,188,20)]
go2t = {t["go"]: k for k, t in TR.items() if t["go"]}
for go, (fid, g) in MF.items():
    if g not in AB or go not in go2t: continue
    c, e = AB[g]; tid = go2t[go]; P, R, S = mundo(tid)
    cs = [np.array(P) + qrot(R, np.array(S) * (c + np.array(s) * e)) for s in itertools.product((-1,1), repeat=3)]
    cs = np.array(cs); mn, mx = cs.min(0), cs.max(0)
    tam = (mx - mn)[[0,2]].max()
    if tam > 70: continue
    for cx, cz, r in ROT:
        # ponto do AABB (xz) mais perto do centro
        qx = np.clip(cx, mn[0], mx[0]); qz = np.clip(cz, mn[2], mx[2]); d = np.hypot(qx-cx, qz-cz)
        if d < r + 6 and mx[1] > -1 and mn[1] < 3:
            print("%s|d=%.1f|tam=%.1f|y=%.2f..%.2f|%s|%s|%s" % ((cx,cz), d, tam, mn[1], mx[1], caminho(tid), mapa[g].split("Assets/")[-1].replace("\\","/"), GO[go]["ativo"]))
