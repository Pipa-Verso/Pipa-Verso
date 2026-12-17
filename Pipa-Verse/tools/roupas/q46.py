import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, tenis_ref, texturas as tx, foto
for m in (camisa, tenis_ref, tx, foto): importlib.reload(m)
from collections import Counter
col = bpy.data.collections['Tenis']
for n in ('Tenis_base', 'Tenis_T1', 'Tenis_T2', 'Tenis_T3', 'Tenis_T4'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o)
b = camisa.objeto('Tenis_base', tenis_ref.tenis(), 'Tenis', (0.9, 0.9, 0.9, 1)); b.hide_viewport = b.hide_render = True
for p in b.data.polygons: p.use_smooth = True
print('TAGS', Counter(int(d.value) for d in b.data.attributes['peca'].data))
for n in range(1, 5):
    nome = f'Tenis_T{n}'; o = b.copy(); o.data = b.data.copy(); o.name = nome; col.objects.link(o); o.hide_viewport = o.hide_render = False
    t0 = time.time(); tx.fazer(nome, tx.TN[n]); print('TNX', nome, round(time.time() - t0, 1))
    for p in o.data.polygons: p.use_smooth = True
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for n in range(1, 5):
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != f'Tenis_T{n}')
    G = ['Corpo_F', 'Tenis']
    foto.ver(f'q39_T{n}_34', G, '34', perto=((0.07, -0.05, 0.04), 0.34))
    foto.ver(f'q39_T{n}_lado', G, 'lado', perto=((0.07, -0.05, 0.04), 0.34))
    foto.ver(f'q39_T{n}_frente', G, 'frente', perto=((0.0, -0.05, 0.05), 0.42))
for o in col.objects: o.hide_viewport = o.hide_render = o.name.endswith('_base')
bpy.ops.wm.save_mainfile()
