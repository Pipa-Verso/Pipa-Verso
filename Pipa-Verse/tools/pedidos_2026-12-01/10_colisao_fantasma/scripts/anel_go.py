# Para um objeto da cena (pelo fim do caminho): triângulos VISUAIS e de COLISÃO no anel da rotatória, em coordenadas do mundo.
import sys, numpy as np, base, malha; base.carregar(sys.argv[1]); from base import *
A = os.environ.get("PV_ASSETS", r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/")
alvo = sys.argv[2]; cx, cz, ri, re_ = float(sys.argv[3]), float(sys.argv[4]), float(sys.argv[5]), float(sys.argv[6])
def M3(r, s):
    x,y,z,w = r; R = np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
    return R*np.array(s)
for gid, g in GO.items():
    tid = GO2TR.get(gid)
    if not tid or not caminho(tid).endswith(alvo): continue
    P, R, S = mundo(tid); M = M3(R, S); print(caminho(tid), "pos", P, "rot", R, "esc", S)
    fontes = [("VISUAL", MF.get(gid))] + [("COLISAO", c.get("mesh")) for c in COL if c["go"] == gid and c["cls"] == "64"]
    for nome, mm in fontes:
        if not mm or not mm[1]: continue
        m = malha.ler(A + G[mm[1]], mm[0]); W = m["pos"] @ M.T + np.array(P); T = W[m["tri"]]
        d = np.hypot(T[:,:,0]-cx, T[:,:,2]-cz)
        sel = ((d > ri) & (d < re_)).any(1) & (T[:,:,1].max(1) > 0.05) & (T[:,:,1].min(1) < 2.5)
        print("==", nome, G[mm[1]].split("/")[-1], "tri", len(T), "no anel", sel.sum())
        for t in T[sel][:24]:
            print("   x %.2f..%.2f z %.2f..%.2f y %.3f..%.3f  área %.2f" % (t[:,0].min(), t[:,0].max(), t[:,2].min(), t[:,2].max(), t[:,1].min(), t[:,1].max(), 0.5*np.linalg.norm(np.cross(t[1]-t[0], t[2]-t[0]))))
