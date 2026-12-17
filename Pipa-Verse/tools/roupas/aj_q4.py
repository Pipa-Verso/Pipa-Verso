import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import ali_pesos as AP; importlib.reload(AP)
nomes = [b for b in AP.LOTE2] + [v for l in AP.LOTE2.values() for v in l]; ruins = 0
for n in nomes:
    for suf, esq in (('', 'Esq_F'), ('_M', 'Esq_M')):
        o = bpy.data.objects.get(n + suf)
        if not o: print('FALTA', n + suf); ruins += 1; continue
        tri = sum(len(p.vertices) - 2 for p in o.data.polygons)
        arm = [m.object.name for m in o.modifiers if m.type == 'ARMATURE']
        if not (tri <= 7500 and arm == [esq] and o.parent and o.parent.name == esq and len(o.vertex_groups) > 0): print('PROBLEMA', n + suf, tri, arm); ruins += 1
print('conferidas', len(nomes) * 2, 'problemas', ruins)
