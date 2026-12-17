import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.hdri(); sc = bpy.context.scene
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for n in (3, 5):
    c = bpy.data.collections[f'CLC_{n}']
    if c.name not in sc.collection.children: sc.collection.children.link(c)
    G = ['Corpo_F', f'CLC_{n}']
    foto.ver(f'q29_C{n}_lado', G, 'lado', perto=((0, 0, 0.45), 1.10))
    foto.ver(f'q29_C{n}_barra', G, '34', perto=((0.03, 0, 0.16), 0.40))
    foto.ver(f'q29_C{n}_rasgo', G, 'frente', perto=((0.064, -0.05, 0.53), 0.22))
    sc.collection.children.unlink(c)
for cc in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(cc.name)
    if lc: lc.hide_viewport = cc.name not in ('Vitrine_Calcas', 'Foto')
