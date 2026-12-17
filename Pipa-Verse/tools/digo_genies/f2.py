import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
d = bpy.data.objects['Digo_novo_malha']
dg = bpy.context.evaluated_depsgraph_get(); m = d.evaluated_get(dg).to_mesh()
P = np.array([(d.matrix_world @ v.co)[:] for v in m.vertices]); d.evaluated_get(dg).to_mesh_clear()
# cabeça do Digo: acima do pescoço (largura mínima entre 1,2 e 1,4)
for z in np.arange(1.20, 1.60, 0.02):
    s = P[np.abs(P[:, 2] - z) < 0.006]
    if len(s): print(f"digo z{z:.2f} larg {s[:,0].max()-s[:,0].min():.3f} prof {s[:,1].max()-s[:,1].min():.3f} xc {(s[:,0].max()+s[:,0].min())/2:.3f} yfrente {s[:,1].min():.3f}")
