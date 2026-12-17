import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
col = bpy.data.collections['Tenis']
for n in (5, 6):
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != f'Tenis_T{n}')
    foto.ver(f'q42_T{n}_topo', ['Tenis'], 'topo', perto=((0.0, -0.05, 0.02), 0.45))
for o in col.objects: o.hide_viewport = o.hide_render = o.name.endswith('_base') or o.name.startswith('Ref')
