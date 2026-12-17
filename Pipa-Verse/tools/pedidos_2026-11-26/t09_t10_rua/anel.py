# Triângulos de cada malha grande que caem no anel de asfalto das rotatórias (r-1 .. r+9 m do centro).
import pickle, numpy as np, re
from mundo import *
import malha_unity as MU
ROT = [(180,188,15),(562,188,15),(180,70,15),(180,559,11),(562,559,11),(562,-130,11),(-205,188,11),(999,188,11)]
res = pickle.load(open("grandes.pkl","rb"))
for tid, go, g, p, hit in res:
    if "Sinalizacao" in p or "Ruas_ligacao" in p: continue
    try: m = MU.ler(p)
    except Exception as e: print("ERRO", p, e); continue
    P, R, S = mundo(tid)
    W = np.array([np.array(P) + qrot(R, np.array(S)*v) for v in m["pos"]]) if len(m["pos"]) < 200000 else None
    if W is None:
        # rotação ~identidade na prática: aplica vetorizado
        x,y,z,w = R; M = np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
        W = (m["pos"]*np.array(S)) @ M.T + np.array(P)
    tam = 2 if m["fmt"]==0 else 4
    for si, s in enumerate(m["subs"]):
        idx = m["idx"][s["firstByte"]//tam: s["firstByte"]//tam + s["indexCount"]].reshape(-1,3) + s["baseVertex"]
        C = W[idx].mean(1)
        for cx, cz, r in ROT:
            d = np.hypot(C[:,0]-cx, C[:,2]-cz)
            sel = (d > r+0.3) & (d < r+8)
            if sel.sum():
                print("%-70s sub%d rot(%d,%d) tris=%d y=%.2f..%.2f" % (caminho(tid)[-70:], si, cx, cz, sel.sum(), W[idx[sel]][:,:,1].min(), W[idx[sel]][:,:,1].max()))
