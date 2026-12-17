import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
col = bpy.data.collections['Calcas']
for n in (3, 5):
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != f'Calca_C{n}')
    foto.ver(f'q24_C{n}_rasgo', ['Corpo_F', 'Calcas'], 'frente', perto=((0.068, -0.05, 0.57), 0.14))
for o in col.objects: o.hide_viewport = o.hide_render = o.name.endswith('_base')
