import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, preparar, ali_pesos as AP
for m in (pesos, P, preparar, AP): importlib.reload(m)
for base, vs in (('A1_Calca', ['A1_Calca_Roxo', 'A1_Calca_Azul']), ('A6_Calca', ['A6_Calca_Lilas', 'A6_Calca_Verde', 'A6_Calca_Azul'])):
    a, d = AP.processar(base)
    print('PREP', base, 'tri', a, '->', d)
    for v in vs: AP.variante(base, v)
    for suf, s in (('', 'F'), ('_M', 'M')):
        print('DEPOIS', base + suf, AP.medir_dentro(base + suf, s, ('passo', 'agachar')))
o = bpy.data.objects.get('A1_Calca_novo')
if o: bpy.data.objects.remove(o)
c = bpy.data.collections.get('A1_Teste')
if c: bpy.data.collections.remove(c)
for n in ('A1_Calca', 'A1_Calca_Roxo', 'A1_Calca_Azul', 'A6_Calca', 'A6_Calca_Lilas', 'A6_Calca_Verde', 'A6_Calca_Azul'):
    for suf, esq in (('', 'Esq_F'), ('_M', 'Esq_M')):
        o = bpy.data.objects[n + suf]
        tri = sum(len(p.vertices) - 2 for p in o.data.polygons)
        arm = [m.object.name for m in o.modifiers if m.type == 'ARMATURE']
        print('CONF', n + suf, tri, arm, o.parent.name if o.parent else None, len(o.vertex_groups), [m.name for m in o.data.materials])
bpy.ops.wm.save_mainfile(); print('SALVO')
