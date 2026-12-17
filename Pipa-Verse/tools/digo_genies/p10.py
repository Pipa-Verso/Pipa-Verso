import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import cabeca_meshy as CM, foto; importlib.reload(CM); importlib.reload(foto)
print(CM.fazer())
C = ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabeca']
for v in ('frente', '34', 'lado2', 'costas'): foto.ver('k8_' + v, C, v, perto=((0, 0, 0.80), 3.4))
for v in ('frente', '34', 'lado2', 'costas'): foto.ver('k8_pesc_' + v, C, v, perto=((0, 0.02, 1.2), 0.45))
bpy.ops.wm.save_mainfile()
# conferência: pescoço do Genies não pode aparecer fora da cabeça nova (vértice da pele 3 que ficou e está fora do volume da cabeça)
import numpy as np
from mathutils.bvhtree import BVHTree
import bmesh
cab = bpy.data.objects['Digo_cabeca']; g3 = bpy.data.objects['Digo_genies_3_pele']
dg = bpy.context.evaluated_depsgraph_get()
bm = bmesh.new(); bm.from_object(cab, dg); arv = BVHTree.FromBMesh(bm)
P = np.array([v.co[:] for v in g3.data.shape_keys.key_blocks['Digo'].data]); ok = np.array([1.211 < p[2] <= 1.235 for p in P])
fora = 0
for p in P[ok]:
    loc, n, i, d = arv.find_nearest(p)
    if loc is not None and (p - np.array(loc[:])) @ np.array(n[:]) > 0.0005: fora += 1
print('pele do Genies acima de 1,21 m e fora da cabeça nova:', fora, 'de', int(ok.sum()))
