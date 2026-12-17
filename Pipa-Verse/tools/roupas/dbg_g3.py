import bpy, sys; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P
o = bpy.data.objects['Corpo_F_3_pele']; print('G3', [g.name for g in o.vertex_groups])
for n in ('Corpo_F_9_sobrancelha', 'Corpo_F_10_cilios'): print('G', n, [g.name for g in bpy.data.objects[n].vertex_groups])
esq = bpy.data.objects['Esq_F']
print('PAIS', [(b.name, b.parent.name if b.parent else None) for b in esq.data.bones if b.name in P.CIMA])
