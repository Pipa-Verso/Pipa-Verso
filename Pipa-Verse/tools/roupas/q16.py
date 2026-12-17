import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.hdri()
for o in bpy.data.collections['Corpo_F'].objects: o.hide_viewport = o.hide_render = o.get('papel') == 'roupa'
sc = bpy.context.scene
for n in range(1, 7):
    c = bpy.data.collections[f'MLC_{n}']
    if c.name not in sc.collection.children: sc.collection.children.link(c)
    G = ['Corpo_F', f'MLC_{n}']
    foto.ver(f'q14_M{n}_frente', G, 'frente', perto=((0, 0, 0.92), 1.5))
    foto.ver(f'q14_M{n}_costas', G, 'costas', perto=((0, 0, 0.92), 1.5))
    foto.ver(f'q14_M{n}_perto', G, '34', perto=((0.02, -0.03, 1.03), 0.50))
    sc.collection.children.unlink(c)
for c in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(c.name)
    if lc: lc.hide_viewport = c.name not in ('Vitrine_Moletons', 'Foto')
