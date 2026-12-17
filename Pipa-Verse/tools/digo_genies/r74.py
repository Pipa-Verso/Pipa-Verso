import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, conjuntos as CJ; importlib.reload(V); importlib.reload(CJ)
objs = CJ.trazer(2); V.deformar(objs)
o = bpy.data.objects['Moletom_M5_Digo_M']; me = o.data
C = np.array([v.co[:] for v in me.shape_keys.key_blocks['Digo'].data]); B = np.array([v.co[:] for v in me.shape_keys.key_blocks['Base'].data])
vals = np.array([x.value for x in me.attributes['peca'].data])
for k in np.unique(vals):
    vs = sorted({i for p in me.polygons if vals[p.index] == k for i in p.vertices}); Q = C[vs]
    print('peça', k, len(vs), 'x', Q[:, 0].min().round(3), Q[:, 0].max().round(3), 'z', Q[:, 2].min().round(3), Q[:, 2].max().round(3))
S = np.array([v.co[:] for v in bpy.data.objects['Digo_genies_6_pele'].data.shape_keys.key_blocks['Digo'].data])
SB = np.array([v.co[:] for v in bpy.data.objects['Digo_genies_6_pele'].data.shape_keys.key_blocks['Base'].data])
a = bpy.data.objects['Esq_Digo_genies']
for nm in ('LeftHandBind', 'LeftForeArmBind', 'LeftArmBind'):
    b = a.data.bones.get(nm); print(nm, None if b is None else np.round(a.matrix_world @ b.head_local, 3))
print([b.name for b in a.data.bones if 'Left' in b.name and ('Hand' in b.name or 'Arm' in b.name)][:20])
m = S[:, 0] > 0.3; print('pele braço Digo x max', S[:, 0].max().round(3), '| base x max', SB[:, 0].max().round(3))
