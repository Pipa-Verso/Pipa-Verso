# I07c — há fresta no piso novo em volta de um ponto? Varre uma grade fina (1 mm) de 2 cm em volta e diz onde NENHUM chão (ny>0,3)
# do estado c (Calcadas+Asfalto+Preenchimento de novos_c, pisos de novos/ e Assets) cobre.
import os, sys, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(AQUI, "..", "i07_calcada")); sys.path.insert(0, AQUI)
os.environ["I07C_RODADA"] = "9"
import gerar_c as C
from analisar import tris_sub
import json
rel = json.load(open(os.path.join(AQUI, "novos_c", "relatorio_c.json"), encoding="utf-8"))
p = C.Pisos(ny_min=0.3)
pre = C.ler(os.path.join(AQUI, "novos_c", rel["arquivos"][C.RP_PRE]["novo"])); Pp = pre["pos"].astype(np.float64)
TP = np.vstack([Pp[tris_sub(pre, k)] for k in range(len(pre["subs"])) if len(tris_sub(pre, k))])
def cobre_pre(x, z):
    s = (TP[:, :, 0].min(1) <= x) & (TP[:, :, 0].max(1) >= x) & (TP[:, :, 2].min(1) <= z) & (TP[:, :, 2].max(1) >= z)
    for a, b, c in TP[s]:
        v0 = b - a; v1 = c - a; d = v0[0] * v1[2] - v0[2] * v1[0]
        if abs(d) < 1e-14: continue
        u = ((x - a[0]) * v1[2] - (z - a[2]) * v1[0]) / d; v = (v0[0] * (z - a[2]) - v0[2] * (x - a[0])) / d
        if u >= -1e-7 and v >= -1e-7 and u + v <= 1 + 1e-7: return True
    return False
for a in sys.argv[1:]:
    x0, z0 = map(float, a.split(",")); vazios = []
    for dx in np.arange(-0.02, 0.0201, 0.001):
        for dz in np.arange(-0.02, 0.0201, 0.001):
            x, z = x0 + dx, z0 + dz
            if not p.todas(x, z) and not cobre_pre(x, z): vazios.append((round(x, 4), round(z, 4)))
    print((x0, z0), "pontos sem chão na grade de 1 mm (41x41):", len(vazios), vazios[:8])
