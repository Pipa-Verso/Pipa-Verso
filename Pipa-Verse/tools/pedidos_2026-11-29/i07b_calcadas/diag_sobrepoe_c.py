# I07c — tamanho das sobreposições piso novo × piso existente que o conferir_c conta (área, largura, vértices envolvidos)
import os, sys, json, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(AQUI, "..", "i07_calcada")); sys.path.insert(0, AQUI)
os.environ["I07C_RODADA"] = "1"
import gerar_c as C
from analisar import tris_sub
from shapely.geometry import Polygon
rel = json.load(open(os.path.join(AQUI, "novos_c", "relatorio_c.json"), encoding="utf-8"))
base = C.Pisos()
for rp in (C.RP_CAL, C.RP_ASF):
    if rp not in rel["arquivos"]: continue
    a = C.ler(C.depois_b(rp)); b = C.ler(os.path.join(AQUI, "novos_c", rel["arquivos"][rp]["novo"])); Pb = b["pos"].astype(np.float64)
    for k in range(len(b["subs"])):
        na = a["subs"][k]["indexCount"] // 3 if k < len(a["subs"]) else 0
        for t in tris_sub(b, k)[na:]:
            p = Pb[t]; q = Polygon([(v[0], v[2]) for v in p])
            if q.area < 1e-8: continue
            for j in base.indices(q.bounds):
                f = base.T[j]; fq = Polygon([(v[0], v[2]) for v in f])
                if not fq.intersects(q): continue
                it = fq.intersection(q)
                if it.area < 1e-6: continue
                L = it.length / 2
                print("(%.2f, %.2f) sobrepõe %.2e m², largura %.3f mm, compr %.3f m | tri novo área %.2e, piso área %.2e, y novo %.4f piso %.4f" % (
                    it.centroid.x, it.centroid.y, it.area, it.area / L * 1000, L, q.area, fq.area, p[:, 1].mean(), f[:, 1].mean()))
