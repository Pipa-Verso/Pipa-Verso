import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas as tx, foto; importlib.reload(tx); importlib.reload(foto)
col = bpy.data.collections['Tenis']
for n in (5, 6):
    o = bpy.data.objects[f'Tenis_T{n}']; o.hide_viewport = o.hide_render = False
    tx.fazer(o.name, tx.TN[n]); print('TNX', o.name)
foto.hdri()
for n in (5, 6):
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != f'Tenis_T{n}')
    G = ['Corpo_F', 'Tenis']
    foto.ver(f'q40_T{n}_cima', G, 'cima', perto=((0.0, -0.07, 0.04), 0.30))
    foto.ver(f'q39_T{n}_34', G, '34', perto=((0.07, -0.05, 0.04), 0.34))
    foto.ver(f'q39_T{n}_lado', G, 'lado', perto=((0.07, -0.05, 0.04), 0.34))
    foto.ver(f'q39_T{n}_frente', G, 'frente', perto=((0.0, -0.05, 0.05), 0.42))
for o in col.objects: o.hide_viewport = o.hide_render = o.name.endswith('_base') or o.name.startswith('Ref')
bpy.ops.wm.save_mainfile()
