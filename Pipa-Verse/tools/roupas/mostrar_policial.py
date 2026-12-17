# mostra só a farda do policial no Blender (corpo masculino + camisa, calça, boné) e enquadra a vista
import bpy
mostrar = ('Corpo_M', 'Policial', 'Esqueleto_Esq_M')
for c in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(c.name)
    if lc: lc.hide_viewport = c.name not in mostrar
for o in bpy.data.collections['Corpo_M'].objects:
    o.hide_viewport = o.get('papel') == 'roupa'
for o in bpy.data.objects: o.select_set(False)
alvos = [o for o in bpy.data.collections['Policial'].objects]
for o in alvos: o.hide_viewport = False; o.select_set(True)
bpy.context.view_layer.objects.active = alvos[0]
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces[0]; sp.region_3d.view_perspective = 'PERSP'; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True
            reg = [r for r in a.regions if r.type == 'WINDOW'][0]
            with bpy.context.temp_override(window=w, area=a, region=reg):
                bpy.ops.view3d.view_axis(type='FRONT')
                bpy.ops.view3d.view_selected()
print('policial na tela:', [o.name for o in alvos])
