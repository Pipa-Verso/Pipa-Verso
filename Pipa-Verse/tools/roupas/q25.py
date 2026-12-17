import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.hdri(); sc = bpy.context.scene
for o in bpy.data.collections['Corpo_F'].objects: o.hide_viewport = o.hide_render = o.get('papel') == 'roupa'
for n in range(1, 7):
    c = bpy.data.collections[f'CLC_{n}']
    if c.name not in sc.collection.children: sc.collection.children.link(c)
    G = ['Corpo_F', f'CLC_{n}']
    foto.ver(f'q23_C{n}_frente', G, 'frente', perto=((0, 0, 0.47), 1.30))
    foto.ver(f'q23_C{n}_costas', G, 'costas', perto=((0, 0, 0.47), 1.30))
    foto.ver(f'q23_C{n}_perto', G, '34', perto=((0.04, -0.02, 0.62), 0.55))
    sc.collection.children.unlink(c)
for c in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(c.name)
    if lc: lc.hide_viewport = c.name not in ('Vitrine_Calcas', 'Foto')
bpy.ops.wm.save_mainfile()
