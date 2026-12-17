import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V; importlib.reload(V)
V.deformar(V.trazer()); V.folga_pescoco(bpy.data.objects['Camiseta_Digo_M']); V.simular_camiseta(bpy.data.objects['Camiseta_Digo_M']); print(V.cordoes())
o = bpy.data.objects['Camiseta_Digo_M']; me = o.data; me.calc_loop_triangles(); T = np.array([t.vertices[:] for t in me.loop_triangles])
B = np.array([v.co[:] for v in me.shape_keys.key_blocks['Base'].data]); F = np.array([v.co[:] for v in me.shape_keys.key_blocks['Digo'].data])
def nrm(P):
    n = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
d = (nrm(B) * nrm(F)).sum(1); vir = np.where(d < 0)[0]
vals = np.array([x.value for x in me.attributes['peca'].data]); tri_f = np.array([t.polygon_index for t in me.loop_triangles])
print('virados', len(vir)); [print(np.round(F[T[i]].mean(0), 3).tolist(), 'peça', int(vals[tri_f[i]]), round(float(d[i]), 2)) for i in vir]
bpy.ops.wm.save_mainfile()
