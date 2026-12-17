import pickle, numpy as np, itertools
from mundo import *
mapa = pickle.load(open("guids.pkl", "rb")); AB = pickle.load(open("aabb.pkl", "rb"))
ROT = [(180,188,24),(562,188,24),(180,70,24),(180,559,20),(562,559,20),(562,-130,20),(-205,188,20),(999,188,20)]
go2t = {t["go"]: k for k, t in TR.items() if t["go"]}
def ativo(tid):
    while tid and tid != "0" and tid in TR:
        t = TR[tid]
        if not t["stripped"] and GO.get(t["go"], {}).get("ativo") == "0": return False
        tid = t["pai"] if not t["stripped"] else (PI.get(t["pi"]) or {}).get("pai")
    return True
res = []
for go, (fid, g) in MF.items():
    if g not in AB or go not in go2t: continue
    c, e = AB[g]; tid = go2t[go]; P, R, S = mundo(tid)
    cs = np.array([np.array(P) + qrot(R, np.array(S) * (c + np.array(s) * e)) for s in itertools.product((-1,1), repeat=3)])
    mn, mx = cs.min(0), cs.max(0)
    if (mx-mn)[[0,2]].max() <= 70: continue
    hit = [ (cx,cz) for cx,cz,r in ROT if np.hypot(np.clip(cx,mn[0],mx[0])-cx, np.clip(cz,mn[2],mx[2])-cz) < r+6 ]
    if hit and mx[1] > -1 and mn[1] < 3 and ativo(tid):
        res.append((tid, go, g, mapa[g], hit))
pickle.dump(res, open("grandes.pkl","wb"))
for tid, go, g, p, hit in res: print(caminho(tid), "|", p.split("Assets/")[-1], "|", len(hit))
