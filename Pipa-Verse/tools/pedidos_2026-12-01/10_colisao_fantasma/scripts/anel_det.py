# Triângulos de colisão (e visuais) de um objeto no anel da rotatória, acima do asfalto.
import sys, numpy as np, malha
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/"
pv, fv, pc, fc = sys.argv[1], int(sys.argv[2]), sys.argv[3], int(sys.argv[4])
cx, cz, ri, re_ = 180, 188, 15.2, 30
for nome, (p, f) in (("VISUAL", (pv, fv)), ("COLISAO", (pc, fc))):
    m = malha.ler(A + p, f); T = m["pos"][m["tri"]]
    # qualquer pedaço do triângulo dentro do anel
    C = T.mean(1); d = np.hypot(T[:,:,0]-cx, T[:,:,2]-cz)
    sel = ((d > ri) & (d < re_)).any(1) & (T[:,:,1].max(1) > 0.05) & (T[:,:,1].min(1) < 2.5)
    print("==", nome, p.split("/")[-1], "tri", len(T), "no anel", sel.sum())
    for t in T[sel][:30]:
        print("   x %.2f..%.2f z %.2f..%.2f y %.3f..%.3f  área %.2f" % (t[:,0].min(), t[:,0].max(), t[:,2].min(), t[:,2].max(), t[:,1].min(), t[:,1].max(), 0.5*np.linalg.norm(np.cross(t[1]-t[0], t[2]-t[0]))))
