import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P; importlib.reload(P)
esq = bpy.data.objects['Esq_F']; P.zerar(esq)
pele = bpy.data.objects['Corpo_F_3_pele']; bon = bpy.data.objects['Bone_gari']
v0, _, _ = P.malha(pele); c0, _, _ = P.malha(bon)
F0 = esq.pose.bones['FaceBind'].matrix.copy()
P.aplicar(esq, 'torcer')
v1, _, _ = P.malha(pele); c1, _, _ = P.malha(bon)
D = esq.matrix_world @ esq.pose.bones['FaceBind'].matrix @ F0.inverted() @ esq.matrix_world.inverted()
dv = sorted(((D @ a - b).length, i) for i, (a, b) in enumerate(zip(v0, v1)))[-5:]
dc = max((D @ a - b).length for a, b in zip(c0, c1))
print('RIG cabeça desvio max', [(round(d*1000,1), tuple(round(x,3) for x in v0[i])) for d, i in dv], 'boné', round(dc*1000,2))
print('MODS', [(m.type, m.name) for m in pele.modifiers], [(m.type) for m in bon.modifiers], pele.data.shape_keys is not None)
P.zerar(esq)
