import bpy
sc = bpy.context.scene; vl = bpy.context.view_layer
mostrar = {'Corpo_F', 'Blusas', 'Shorts'}
for lc in vl.layer_collection.children:
    lc.hide_viewport = lc.name not in mostrar; lc.exclude = False if lc.name in mostrar else lc.exclude
for c in mostrar: bpy.data.collections[c].hide_viewport = False
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for i, n in enumerate(('C1', 'C2', 'C3', 'C4', 'C5')):
    for t in ('Blusa_', 'Short_'):
        o = bpy.data.objects[t + n]; o.hide_viewport = o.hide_render = False; o.hide_set(False); o.location = (i * 0.65, 0, 0)
for o in bpy.data.objects:
    if o.name.endswith('_teste'): o.hide_set(True)
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces[0]; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True
            r3 = sp.region_3d; r3.view_perspective = 'PERSP'
            from mathutils import Vector, Euler
            r3.view_location = Vector((1.3, 0, 0.85)); r3.view_distance = 3.6
            r3.view_rotation = Euler((1.40, 0, 0.0)).to_quaternion()
bpy.ops.wm.save_mainfile(); print('ok')
