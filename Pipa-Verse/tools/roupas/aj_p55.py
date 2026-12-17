import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import ali_pesos as AP; importlib.reload(AP)
for b, vs in (('A1_Calca', ['A1_Calca_Roxo', 'A1_Calca_Azul']), ('A6_Calca', ['A6_Calca_Lilas', 'A6_Calca_Verde', 'A6_Calca_Azul']), ('A9_Calca_azul', ['A9_Calca_cinza'])):
    for v in vs: AP.variante(b, v)
# conferência final: toda peça aprovada tem _M, ARMATURE no esqueleto certo e ≤ 7.500 triângulos
for n in AP.TABELA:
    for suf, esq in (('', 'Esq_F'), ('_M', 'Esq_M')):
        o = bpy.data.objects.get(n + suf)
        if not o: print('FALTA', n + suf); continue
        tri = sum(len(p.vertices) - 2 for p in o.data.polygons)
        arm = [m.object.name for m in o.modifiers if m.type == 'ARMATURE']
        ok = tri <= 7500 and arm == [esq] and o.parent and o.parent.name == esq and len(o.vertex_groups) > 0
        if not ok: print('PROBLEMA', n + suf, tri, arm, o.parent, len(o.vertex_groups))
print('conferidas', len(AP.TABELA) * 2)
bpy.ops.wm.save_mainfile(); print('SALVO')
