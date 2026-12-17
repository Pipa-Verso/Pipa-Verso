import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
o = bpy.data.objects['Calca_jeans_base']
v = np.array([x.co[:] for x in o.data.vertices]); alto = v[v[:, 2] > 0.836]
print('PONTA', len(alto), alto[np.argsort(-alto[:, 2])][:8].round(3).tolist())
foto.ver('q22_lado_cos', ['Corpo_F', 'Calcas'], 'lado', perto=((0.15, 0.02, 0.82), 0.16))
