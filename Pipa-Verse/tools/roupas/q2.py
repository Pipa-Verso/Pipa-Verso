import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas as tx, foto; importlib.reload(tx); importlib.reload(foto)
base = bpy.data.objects['Camiseta_jotaz_base']; col = bpy.data.collections['Jotaz']
for n in (2, 3, 4):                     # moto: reprovadas, apagadas
    o = bpy.data.objects.get(f'Camiseta_J{n}')
    if o: bpy.data.objects.remove(o)
    c = bpy.data.collections.get(f'JZ_{n}')
    if c: bpy.data.collections.remove(c)
sel = [int(a) for a in sys.argv[sys.argv.index('--') + 1:]] if '--' in sys.argv else [7, 8, 9]
for n in sel:
    nome = f'Camiseta_J{n}'; old = bpy.data.objects.get(nome)
    if old: bpy.data.objects.remove(old)
    o = base.copy(); o.data = base.data.copy(); o.name = nome; col.objects.link(o)
    o.hide_viewport = o.hide_render = False
    t0 = time.time(); tx.fazer(nome, tx.JZ[n]); print('JZ', nome, round(time.time() - t0, 1))
base.hide_viewport = True; base.hide_render = True
foto.hdri()
for n in sel:
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != f'Camiseta_J{n}')
    G = ['Corpo_F', 'Jotaz']
    foto.ver(f'q2_J{n}_frente', G, 'frente', perto=((0, 0, 0.90), 1.45))
    foto.ver(f'q2_J{n}_costas', G, 'costas', perto=((0, 0, 0.90), 1.45))
for o in col.objects: o.hide_viewport = o.hide_render = (o.name == 'Camiseta_jotaz_base')
for n in sel:
    o = bpy.data.objects[f'Camiseta_J{n}']; o.hide_viewport = o.hide_render = False
bpy.ops.wm.save_mainfile()
