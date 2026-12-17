import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
vis = {o.name: o.hide_get() for o in bpy.data.collections['Shorts'].objects}
for o in bpy.data.collections['Shorts'].objects: o.hide_set(o.name != 'Short_C1')
lc = bpy.context.view_layer.layer_collection.children['Shorts']; h0 = lc.hide_viewport
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.get('papel') == 'roupa'
foto.ver('a23_c1_sola', ['Corpo_F', 'Shorts'], 'sola', perto=((0, 0, 0.66), 0.7))
foto.ver('a23_c1_frente', ['Corpo_F', 'Shorts'], 'frente', perto=((0, 0, 0.66), 0.7))
for o in bpy.data.collections['Shorts'].objects: o.hide_set(vis[o.name])
lc.hide_viewport = h0
