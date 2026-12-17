import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, camiseta_limpa as CL, conjuntos as CJ, foto, uv_fora
for m in (V, CL, CJ, foto, uv_fora): importlib.reload(m)
ob = bpy.data.objects
objs = CJ.trazer(2); V.deformar(objs)
o = ob['Moletom_M5_Digo_M']; me = o.data
PB = np.array([v.co[:] for v in me.shape_keys.key_blocks['Base'].data]); vals = np.array([x.value for x in me.attributes['peca'].data])
g = CL._distancia_barra_manga(me, PB, vals)
for x0 in (0.20, 0.18, 0.16):
    m = (np.abs(PB[:, 0] - x0) < 0.01) & (PB[:, 2] < 1.0) & (PB[:, 2] > 0.85)
    print('axila x', x0, 'g', np.round(np.percentile(g[m], [5, 50, 95]), 3) if m.any() else '-')
print('punho g==0', int((g == 0).sum()), 'g max finito', round(float(g[g < 9].max()), 3))
