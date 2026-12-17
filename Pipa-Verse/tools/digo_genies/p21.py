import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/p19.py", encoding='utf-8').read())
ob = bpy.data.objects['Digo_cabeca']
ng = len(ob.vertex_groups); mx = max((g.group for v in ob.data.vertices for g in v.groups), default=-1)
print('grupos', ng, 'maior índice usado', mx, [g.name for g in ob.vertex_groups])
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/p20.py", encoding='utf-8').read())
