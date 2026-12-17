import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, detalhes, tenis, texturas as tx, foto
for m in (camisa, detalhes, tenis, tx, foto): importlib.reload(m)
col = bpy.data.collections['Tenis']
for nome, fn in (('Tenis_base', tenis.montar), ('Slide_base', tenis.montar_slide)):
    o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o)
    b = camisa.objeto(nome, fn(), 'Tenis', (0.9, 0.9, 0.9, 1)); b.hide_viewport = b.hide_render = True
for n in range(1, 7):
    nome = f'Tenis_T{n}'; o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o)
    b = bpy.data.objects['Slide_base' if n >= 5 else 'Tenis_base']
    o = b.copy(); o.data = b.data.copy(); o.name = nome; col.objects.link(o); o.hide_viewport = o.hide_render = False
    t0 = time.time(); tx.fazer(nome, tx.TN[n]); print('TNX', nome, round(time.time() - t0, 1))
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for n in range(1, 7):
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != f'Tenis_T{n}')
    G = ['Corpo_F', 'Tenis']
    foto.ver(f'q39_T{n}_34', G, '34', perto=((0.07, -0.05, 0.04), 0.34))
    foto.ver(f'q39_T{n}_lado', G, 'lado', perto=((0.07, -0.05, 0.04), 0.34))
    foto.ver(f'q39_T{n}_frente', G, 'frente', perto=((0.0, -0.05, 0.05), 0.42))
for o in col.objects: o.hide_viewport = o.hide_render = o.name.endswith('_base') or o.name.startswith('Ref')
bpy.ops.wm.save_mainfile()
