import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, jeans, detalhes, texturas as tx, foto
for m in (camisa, calca, detalhes, jeans, tx, foto): importlib.reload(m)
col = bpy.data.collections['Calcas']
old = bpy.data.objects.get('Calca_jeans_base')
if old: bpy.data.objects.remove(old)
b = camisa.objeto('Calca_jeans_base', jeans.montar(), 'Calcas', (0.12, 0.18, 0.32, 1)); b.hide_viewport = b.hide_render = True
sel = [1, 2, 3, 4, 5, 6]
for n in sel:
    nome = f'Calca_C{n}'; o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o)
    o = b.copy(); o.data = b.data.copy(); o.name = nome; col.objects.link(o); o.hide_viewport = o.hide_render = False
    t0 = time.time(); tx.fazer(nome, tx.JN[n]); print('JNX', nome, round(time.time() - t0, 1))
foto.hdri()
for o in bpy.data.collections['Corpo_F'].objects: o.hide_viewport = o.hide_render = o.get('papel') == 'roupa'
for n in sel:
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != f'Calca_C{n}')
    G = ['Corpo_F', 'Calcas']
    foto.ver(f'q23_C{n}_frente', G, 'frente', perto=((0, 0, 0.47), 1.30))
    foto.ver(f'q23_C{n}_costas', G, 'costas', perto=((0, 0, 0.47), 1.30))
    foto.ver(f'q23_C{n}_perto', G, '34', perto=((0.04, -0.02, 0.70), 0.40))
for o in col.objects: o.hide_viewport = o.hide_render = o.name.endswith('_base')
bpy.ops.wm.save_mainfile()
