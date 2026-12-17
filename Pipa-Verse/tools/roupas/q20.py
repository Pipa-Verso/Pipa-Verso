import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.hdri(); sc = bpy.context.scene
for o in bpy.data.collections['Corpo_F'].objects: o.hide_viewport = o.hide_render = o.get('papel') == 'roupa'
for n in (4, 5, 6):
    c = bpy.data.collections[f'MLC_{n}']
    if c.name not in sc.collection.children: sc.collection.children.link(c)
    foto.ver(f'q20_M{n}_34c', ['Corpo_F', f'MLC_{n}'], '34c', perto=((0, 0.03, 1.0), 1.0))
    sc.collection.children.unlink(c)
for c in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(c.name)
    if lc: lc.hide_viewport = c.name not in ('Vitrine_Moletons', 'Foto')
