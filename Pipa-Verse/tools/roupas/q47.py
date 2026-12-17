import bpy, sys, importlib, time, bmesh; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, tenis, tenis_ref, texturas as tx, foto
for m in (camisa, tenis, tenis_ref, tx, foto): importlib.reload(m)
col = bpy.data.collections['Tenis']
for n in ('Slide_base', 'Tenis_T5', 'Tenis_T6'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o)
b = camisa.objeto('Slide_base', tenis_ref.slide(), 'Tenis', (0.9, 0.9, 0.9, 1)); b.hide_viewport = b.hide_render = True
bm = bmesh.new(); bm.from_mesh(b.data); print('SLD', len(b.data.vertices), 'bordas abertas da sola', sum(1 for e in bm.edges if e.is_boundary and all(v.co.z < 0.0 for v in e.verts)))
for n in (5, 6):
    nome = f'Tenis_T{n}'; o = b.copy(); o.data = b.data.copy(); o.name = nome; o.hide_viewport = o.hide_render = False
    c = bpy.data.collections.get(f'TNC_{n}')
    (c or col).objects.link(o)
    if c: bpy.context.scene.collection.children.link(c)
    tx.fazer(nome, tx.TN[n]); print('TNX', nome)
    for p in o.data.polygons: p.use_smooth = True
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for n in (5, 6):
    G = ['Corpo_F', f'TNC_{n}']
    for v, pp in (('34', ((0.07, -0.05, 0.03), 0.34)), ('lado', ((0.07, -0.05, 0.03), 0.34)), ('frente', ((0.0, -0.05, 0.04), 0.42)), ('34c', ((0.07, 0.0, 0.03), 0.34)), ('lado2', ((-0.07, -0.05, 0.03), 0.34))):
        foto.ver(f'q47_T{n}_{v}', G, v, perto=pp)
    bpy.context.scene.collection.children.unlink(bpy.data.collections[f'TNC_{n}'])
for cc in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(cc.name)
    if lc: lc.hide_viewport = cc.name not in ('Vitrine_Tenis', 'Foto')
bpy.ops.wm.save_mainfile()
