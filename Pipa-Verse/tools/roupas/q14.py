import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas as tx, foto; importlib.reload(tx); importlib.reload(foto)
col = bpy.data.collections['Moletons']
sel = [5, 6]
for n in sel:
    nome = f'Moletom_M{n}'; old = bpy.data.objects.get(nome)
    if old: bpy.data.objects.remove(old)
    b = bpy.data.objects[f'Moletom_M{n}_base']; o = b.copy(); o.data = b.data.copy(); o.name = nome; col.objects.link(o)
    o.hide_viewport = o.hide_render = False
    t0 = time.time(); tx.fazer(nome, tx.ML[n]); print('MLX', nome, round(time.time() - t0, 1))
foto.hdri()
for n in sel:
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != f'Moletom_M{n}')
    foto.ver(f'q14_M{n}_frente', ['Corpo_F', 'Moletons'], 'frente', perto=((0, 0, 0.92), 1.5))
    foto.ver(f'q14_M{n}_costas', ['Corpo_F', 'Moletons'], 'costas', perto=((0, 0, 0.92), 1.5))
    foto.ver(f'q14_M{n}_perto', ['Corpo_F', 'Moletons'], '34', perto=((0.02, -0.03, 1.03), 0.50))
for o in col.objects: o.hide_viewport = o.hide_render = o.name.endswith('_base')
bpy.ops.wm.save_mainfile()
