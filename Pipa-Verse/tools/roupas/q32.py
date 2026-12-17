import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, jeans, bermuda, detalhes, texturas as tx, foto
for m in (camisa, calca, detalhes, jeans, bermuda, tx, foto): importlib.reload(m)
col = bpy.data.collections['Bermudas']
for nome, fn in (('Bermuda_jeans_base', lambda: bermuda.montar(bermuda.JEANS, 'jeans')), ('Bermuda_elastico_base', lambda: bermuda.montar(bermuda.ELASTICO, 'elastico'))):
    o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o)
    b = camisa.objeto(nome, fn(), 'Bermudas', (0.2, 0.2, 0.2, 1)); b.hide_viewport = b.hide_render = True
BASE = {1: 'Bermuda_jeans_base'}
for n in range(1, 7):
    nome = f'Bermuda_B{n}'; o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o)
    b = bpy.data.objects[BASE.get(n, 'Bermuda_elastico_base')]
    o = b.copy(); o.data = b.data.copy(); o.name = nome; col.objects.link(o); o.hide_viewport = o.hide_render = False
    t0 = time.time(); tx.fazer(nome, tx.BM[n]); print('BMX', nome, round(time.time() - t0, 1))
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for n in range(1, 7):
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != f'Bermuda_B{n}')
    G = ['Corpo_F', 'Bermudas']
    foto.ver(f'q32_B{n}_frente', G, 'frente', perto=((0, 0, 0.62), 0.95))
    foto.ver(f'q32_B{n}_costas', G, 'costas', perto=((0, 0, 0.62), 0.95))
    foto.ver(f'q32_B{n}_perto', G, '34', perto=((0.04, -0.02, 0.60), 0.50))
for o in col.objects: o.hide_viewport = o.hide_render = o.name.endswith('_base')
bpy.ops.wm.save_mainfile()
