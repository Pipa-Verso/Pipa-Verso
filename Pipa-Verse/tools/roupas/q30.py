import bpy, sys, importlib, os; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, jeans, bermuda, detalhes, foto
for m in (camisa, calca, detalhes, jeans, bermuda, foto): importlib.reload(m)
alvo = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/Bermudas_QuebradaStore.blend"
if os.path.basename(bpy.data.filepath) != 'Bermudas_QuebradaStore.blend':
    bpy.ops.wm.save_mainfile()
    for c in [c for c in bpy.data.collections if c.name in ('Vitrine_Calcas', 'Calcas', 'Calcas_teste') or c.name.startswith('CLC_')]:
        for o in list(c.objects): bpy.data.objects.remove(o)
        bpy.data.collections.remove(c)
    bpy.ops.wm.save_as_mainfile(filepath=alvo)
print('arquivo', bpy.data.filepath)
col = bpy.data.collections.get('Bermudas') or bpy.data.collections.new('Bermudas')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
PECAS = [('Bermuda_jeans_base', lambda: bermuda.montar(bermuda.JEANS, 'jeans'), (0.2, 0.3, 0.5, 1)),
         ('Bermuda_elastico_base', lambda: bermuda.montar(bermuda.ELASTICO, 'elastico'), (0.08, 0.08, 0.09, 1))]
for nome, fn, cor in PECAS:
    old = bpy.data.objects.get(nome)
    if old: bpy.data.objects.remove(old)
    o = camisa.objeto(nome, fn(), 'Bermudas', cor)
    print('BRM', nome, len(o.data.vertices), 'vert', sum(len(p.vertices) - 2 for p in o.data.polygons), 'tri')
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for nome, *_ in PECAS:
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != nome)
    G = ['Corpo_F', 'Bermudas']
    foto.ver(f'q30_{nome}_frente', G, 'frente', perto=((0, 0, 0.62), 0.70))
    foto.ver(f'q30_{nome}_costas', G, 'costas', perto=((0, 0, 0.62), 0.70))
    foto.ver(f'q30_{nome}_lado', G, 'lado', perto=((0, 0, 0.62), 0.70))
    foto.ver(f'q30_{nome}_34', G, '34', perto=((0.03, -0.02, 0.64), 0.50))
bpy.ops.wm.save_mainfile()
