import bpy, bmesh, numpy as np, sys; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import unir
ob = bpy.data.objects['Digo_cabeca']; bm = bmesh.new(); bm.from_mesh(ob.data)
for l, f in unir.lacos(bm, lambda e: True):
    q = np.array([v.co[:] for v in l])
    if q[:, 2].min() < 1.35: print(len(l), 'fechado' if f else 'aberto', 'centro', q.mean(0).round(3), 'z', q[:,2].min().round(3), q[:,2].max().round(3))
# faces finas/compridas (rebarba) na faixa da mandíbula
fs = [f for f in bm.faces if f.material_index == 0 and 1.19 < f.calc_center_median().z < 1.29]
asp = []
for f in fs:
    es = [e.calc_length() for e in f.edges]; a = f.calc_area()
    asp.append((max(es) ** 2 / max(a, 1e-12), f.calc_center_median()))
asp.sort(key=lambda t: -t[0]); print('faces mais finas:', [(round(a, 1), tuple(round(x, 3) for x in c)) for a, c in asp[:8]])
