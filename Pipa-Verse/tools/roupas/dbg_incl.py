import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P; importlib.reload(P)
gen = bpy.data.objects['Genies_teste']; esq = bpy.data.objects['Esq_F']
for q in (0, 10, 19, 29):
    P.seguir(esq, gen, 'andar_jeito_1_APROVADA', q)
    a = esq.pose.bones['HipsBind'].head; b = esq.pose.bones['HeadBind'].head
    ga = gen.matrix_world @ gen.pose.bones['HipsBind'].head; gb = gen.matrix_world @ gen.pose.bones['HeadBind'].head
    print('INC', q, 'nosso quadril->cabeça', tuple(round(x, 3) for x in (b - a)), 'genies', tuple(round(x, 3) for x in (gb - ga)))
for n in ('Jaw', 'Face', 'MouthBind', 'JawBind', 'MouthInnerBind'):
    b = gen.data.bones[n]; print('INC rest', n, b.parent.name if b.parent else None, tuple(round(x,3) for x in (gen.matrix_world @ b.head_local)), tuple(round(x,3) for x in P.seguir.cache[1][n]))
P.zerar(esq)
