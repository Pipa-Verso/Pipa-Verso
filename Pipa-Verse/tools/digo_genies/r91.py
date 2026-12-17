# vinco do bolso: faces do bolso (3) e do painel (0) com dobra nova, fora do zíper
import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V; importlib.reload(V)
print(bpy.data.filepath)
mol = bpy.data.objects['Moletom_M5_Digo_M']; me = mol.data
vals = np.array([x.value for x in me.attributes['peca'].data])
r = V.dobras_frente(mol, caixa=((-0.16, 0.16), (-1.0, 0.0), (0.70, 0.90)))
r = [x for x in r if abs(x[1][0]) > 0.035]
for a, c, k in r[:14]:
    fs = [p.index for p in me.polygons if k in p.edge_keys]
    print(round(a, 1), np.round(c, 3).tolist(), 'peças', [int(vals[f]) for f in fs])
