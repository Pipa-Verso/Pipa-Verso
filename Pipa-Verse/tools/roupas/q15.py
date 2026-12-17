import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, moletom, detalhes, texturas as tx, foto
for m in (camisa, camiseta, detalhes, moletom, tx, foto): importlib.reload(m)
for im in list(bpy.data.images):
    if im.filepath and 'M6_escudo' in im.filepath: im.reload()
col = bpy.data.collections['Moletons']
for nome in ('Moletom_M6_base', 'Moletom_M6'):
    o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o)
b = camisa.objeto('Moletom_M6_base', moletom.montar_capuz(moletom.CAPUZ, False, 'inteiro', com_cordao=False), 'Moletons', (0.6, 0.05, 0.06, 1))
o = b.copy(); o.data = b.data.copy(); o.name = 'Moletom_M6'; col.objects.link(o)
t0 = time.time(); tx.fazer('Moletom_M6', tx.ML[6]); print('MLX M6', round(time.time() - t0, 1))
foto.hdri()
for x in col.objects: x.hide_viewport = x.hide_render = (x.name != 'Moletom_M6')
foto.ver('q14_M6_frente', ['Corpo_F', 'Moletons'], 'frente', perto=((0, 0, 0.92), 1.5))
foto.ver('q14_M6_costas', ['Corpo_F', 'Moletons'], 'costas', perto=((0, 0, 0.92), 1.5))
foto.ver('q14_M6_perto', ['Corpo_F', 'Moletons'], '34', perto=((0.02, -0.03, 1.03), 0.50))
for x in col.objects: x.hide_viewport = x.hide_render = x.name.endswith('_base')
bpy.ops.wm.save_mainfile()
