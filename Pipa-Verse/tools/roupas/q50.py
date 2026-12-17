import bpy, sys, importlib, bmesh; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, tenis_ref, texturas as tx, foto
for m in (camisa, tenis_ref, tx, foto): importlib.reload(m)
for n in ('Tenis_base', 'Tenis_T1', 'Tenis_T2', 'Tenis_T3', 'Tenis_T4'):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o)
b = camisa.objeto('Tenis_base', tenis_ref.tenis(), 'Tenis', (0.9, 0.9, 0.9, 1)); b.hide_viewport = b.hide_render = True
bm = bmesh.new(); bm.from_mesh(b.data); lay = bm.faces.layers.int.get('peca')
sola_e = {e for f in bm.faces if f[lay] == 1 for e in f.edges}
print('SOLA bordas abertas', sum(1 for e in sola_e if e.is_boundary), 'arestas>2', sum(1 for e in sola_e if len(e.link_faces) > 2), 'vert', len(b.data.vertices))
sc = bpy.context.scene
for n in range(1, 5):
    nome = f'Tenis_T{n}'; o = b.copy(); o.data = b.data.copy(); o.name = nome; o.hide_viewport = o.hide_render = False
    c = bpy.data.collections[f'TNC_{n}']; c.objects.link(o)
    if c.name not in sc.collection.children: sc.collection.children.link(c)
    tx.fazer(nome, tx.TN[n]); print('TNX', nome)
    for p in o.data.polygons: p.use_smooth = True
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for n in range(1, 5):
    G = ['Corpo_F', f'TNC_{n}']
    for v, pp in (('sola', ((0.0, -0.05, 0.02), 0.40)), ('34', ((0.07, -0.05, 0.04), 0.34)), ('lado', ((0.07, -0.05, 0.04), 0.34)), ('lado2', ((-0.07, -0.05, 0.04), 0.34))):
        foto.ver(f'q50_T{n}_{v}', G, v, perto=pp)
    sc.collection.children.unlink(bpy.data.collections[f'TNC_{n}'])
for cc in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(cc.name)
    if lc: lc.hide_viewport = cc.name not in ('Vitrine_Tenis', 'Foto')
bpy.ops.wm.save_mainfile()
