# I07c — o que cobre pontos dados no estado depois do i07c (novos_c/ sobre novos/): Calcadas, Asfalto e Preenchimento
import sys, os, glob, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(AQUI, "..", "i07_calcada"))
from malha_unity import ler
from analisar import tris_sub
pts = [tuple(map(float, a.split(","))) for a in sys.argv[1:]]
for nm in ("Calcadas_t18", "R1_MalhaViaria_Asfalto", "Preenchimento_frestas_t18"):
    f = glob.glob(os.path.join(AQUI, "novos_c", "*" + nm + ".asset"))
    if not f: continue
    m = ler(f[0]); P = m["pos"].astype(float)
    for k in range(len(m["subs"])):
        T = tris_sub(m, k)
        if not len(T): continue
        for (x, z) in pts:
            c = P[T]; s = np.where((c[:, :, 0].min(1) <= x + 1e-6) & (c[:, :, 0].max(1) >= x - 1e-6) & (c[:, :, 2].min(1) <= z + 1e-6) & (c[:, :, 2].max(1) >= z - 1e-6))[0]
            for i in s:
                a, b, cc = c[i]; v0 = b - a; v1 = cc - a; d = v0[0] * v1[2] - v0[2] * v1[0]
                if abs(d) < 1e-14: continue
                u = ((x - a[0]) * v1[2] - (z - a[2]) * v1[0]) / d; v = (v0[0] * (z - a[2]) - v0[2] * (x - a[0])) / d
                if u >= -1e-7 and v >= -1e-7 and u + v <= 1 + 1e-7:
                    n = np.cross(v0, v1); print((x, z), nm, k, i, "ny %.2f" % (n[1] / (np.linalg.norm(n) + 1e-15)), "y %.4f" % (a[1] + u * v0[1] + v * v1[1]))
