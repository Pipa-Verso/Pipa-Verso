import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, tenis, tenis_ref, texturas as tx, foto
for m in (camisa, tenis, tenis_ref, tx, foto): importlib.reload(m)
col = bpy.data.collections['Tenis']
for nome in [o.name for o in col.objects]:          # as do zero (reprovadas) saem
    bpy.data.objects.remove(bpy.data.objects[nome])
for nome, fn in (('Tenis_base', tenis_ref.tenis), ('Slide_base', tenis_ref.slide)):
    b = camisa.objeto(nome, fn(), 'Tenis', (0.9, 0.9, 0.9, 1)); b.hide_viewport = b.hide_render = True
    for p in b.data.polygons: p.use_smooth = True
    print('BASE', nome, len(b.data.vertices), 'vert', sum(len(p.vertices) - 2 for p in b.data.polygons), 'tri')
for n in range(1, 7):
    nome = f'Tenis_T{n}'
    b = bpy.data.objects['Slide_base' if n >= 5 else 'Tenis_base']
    o = b.copy(); o.data = b.data.copy(); o.name = nome; col.objects.link(o); o.hide_viewport = o.hide_render = False
    t0 = time.time(); tx.fazer(nome, tx.TN[n]); print('TNX', nome, round(time.time() - t0, 1))
    for p in o.data.polygons: p.use_smooth = True
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for n in range(1, 7):
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != f'Tenis_T{n}')
    G = ['Corpo_F', 'Tenis']
    foto.ver(f'q39_T{n}_34', G, '34', perto=((0.07, -0.05, 0.04), 0.34))
    foto.ver(f'q39_T{n}_lado', G, 'lado', perto=((0.07, -0.05, 0.04), 0.34))
    foto.ver(f'q39_T{n}_frente', G, 'frente', perto=((0.0, -0.05, 0.05), 0.42))
for o in col.objects: o.hide_viewport = o.hide_render = o.name.endswith('_base')
bpy.ops.wm.save_mainfile()
