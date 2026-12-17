import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, slide, texturas as tx, foto
for m in (camisa, slide, tx, foto): importlib.reload(m)
col = bpy.data.collections['Tenis']
for n in ('Slide_base', 'Tenis_T5', 'Tenis_T6'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o)
b = camisa.objeto('Slide_base', slide.montar(), 'Tenis', (0.9, 0.9, 0.9, 1)); b.hide_viewport = b.hide_render = True
print('CONF', len(b.data.vertices), 'vert', slide.conferir(b))
for n in (5, 6):
    nome = f'Tenis_T{n}'; o = b.copy(); o.data = b.data.copy(); o.name = nome; o.hide_viewport = o.hide_render = False
    c = bpy.data.collections[f'TNC_{n}']; c.objects.link(o)
    if c.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(c)
    tx.fazer(nome, tx.TN[n]); print('TNX', nome)
    for p in o.data.polygons: p.use_smooth = True
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for n in (5, 6):
    G = ['Corpo_F', f'TNC_{n}']
    for v, pp in (('34', ((0.07, -0.06, 0.03), 0.30)), ('lado', ((0.07, -0.06, 0.03), 0.30)), ('frente', ((0.0, -0.06, 0.03), 0.36)),
                  ('lado2', ((-0.07, -0.06, 0.03), 0.30)), ('baixo34', ((0.0, -0.07, 0.03), 0.40))):
        foto.ver(f'q48_T{n}_{v}', G, '34' if v == 'baixo34' else v, perto=pp)
    bpy.context.scene.collection.children.unlink(bpy.data.collections[f'TNC_{n}'])
for cc in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(cc.name)
    if lc: lc.hide_viewport = cc.name not in ('Vitrine_Tenis', 'Foto')
bpy.ops.wm.save_mainfile()
