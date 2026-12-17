# mostra as duas fardas texturizadas lado a lado (gari no corpo F, policial no corpo M), em Material Preview
import bpy
mostrar = ('Corpo_F', 'Corpo_M', 'Gari', 'Policial')
for c in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(c.name)
    if lc: lc.hide_viewport = c.name not in mostrar
for cn in ('Corpo_F', 'Corpo_M'):
    for o in bpy.data.collections[cn].objects: o.hide_viewport = o.get('papel') == 'roupa'
for o in bpy.data.objects: o.select_set(False)
alvos = list(bpy.data.collections['Gari'].objects) + list(bpy.data.collections['Policial'].objects)
for o in alvos: o.hide_viewport = False; o.select_set(True)
bpy.context.view_layer.objects.active = alvos[0]
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces[0]; sp.region_3d.view_perspective = 'PERSP'; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
            reg = [r for r in a.regions if r.type == 'WINDOW'][0]
            with bpy.context.temp_override(window=w, area=a, region=reg):
                bpy.ops.view3d.view_axis(type='FRONT'); bpy.ops.view3d.view_selected()
for o in alvos: o.select_set(False)
print('na tela:', [(o.name, o.data.materials[0].name if o.data.materials else None) for o in alvos])
bpy.ops.wm.save_mainfile(); print('salvo', bpy.data.filepath)
