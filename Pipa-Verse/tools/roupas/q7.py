import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas as tx, foto; importlib.reload(tx); importlib.reload(foto)
col = bpy.data.collections['QS']
BASE = {1: 'Camiseta_basica_base', 2: 'Camiseta_basica_base', 3: 'Camiseta_basica_base', 4: 'Camiseta_basica_base', 5: 'Camiseta_basica_base', 6: 'Polo_base'}
sel = [1, 2, 3, 4, 5, 6]
for n in sel:
    nome = f'Camiseta_Q{n}'; old = bpy.data.objects.get(nome)
    if old: bpy.data.objects.remove(old)
    b = bpy.data.objects[BASE[n]]; o = b.copy(); o.data = b.data.copy(); o.name = nome; col.objects.link(o)
    t0 = time.time(); tx.fazer(nome, tx.QS[n]); print('QSX', nome, round(time.time() - t0, 1))
foto.hdri()
for n in sel:
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != f'Camiseta_Q{n}')
    foto.ver(f'q7_Q{n}_frente', ['Corpo_F', 'QS'], 'frente', perto=((0, 0, 0.90), 1.45))
    foto.ver(f'q7_Q{n}_perto', ['Corpo_F', 'QS'], 'frente', perto=((0, -0.03, 1.02), 0.55))
for o in col.objects: o.hide_viewport = o.hide_render = o.name.endswith('_base')
bpy.ops.wm.save_mainfile()
