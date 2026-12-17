import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V; importlib.reload(V)
V.deformar(V.trazer()); print(V.folga_pescoco(bpy.data.objects['Camiseta_Digo_M']))
o = bpy.data.objects['Camiseta_Digo_M']; C = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])
at = o.data.attributes.get('peca'); print('atributos', o.data.attributes.keys())
if at:
    vals = np.array([a.value for a in at.data]); print(at.domain, np.unique(vals, return_counts=True))
    if at.domain == 'FACE':
        for k in np.unique(vals):
            vs = {i for p in o.data.polygons if vals[p.index] == k for i in p.vertices}; Q = C[list(vs)]
            print(k, len(vs), 'x', Q[:, 0].min().round(3), Q[:, 0].max().round(3), 'z', Q[:, 2].min().round(3), Q[:, 2].max().round(3))
