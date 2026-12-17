# Mostra triângulos da malha visual e da colisão de um objeto perto de um ponto (x,z), para comparar.
import sys, numpy as np, malha
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/"
v = malha.ler(A + sys.argv[1], 4300000); c = malha.ler(A + sys.argv[2], 4300000)
x, z, r = float(sys.argv[3]), float(sys.argv[4]), float(sys.argv[5])
for nome, m in (("VISUAL", v), ("COLISAO", c)):
    T = m["pos"][m["tri"]]; C = T.mean(1); sel = (np.abs(C[:,0]-x) < r) & (np.abs(C[:,2]-z) < r)
    print("==", nome, sel.sum())
    for t in T[sel][:40]:
        print("   x %.2f..%.2f z %.2f..%.2f y %.3f..%.3f" % (t[:,0].min(), t[:,0].max(), t[:,2].min(), t[:,2].max(), t[:,1].min(), t[:,1].max()))
