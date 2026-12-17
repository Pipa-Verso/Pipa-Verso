import bpy, bmesh
o = bpy.data.objects['A1_Jaqueta_Azul']
for ob in bpy.context.view_layer.objects: ob.select_set(False)
o.select_set(True); bpy.context.view_layer.objects.active = o
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0], active_object=o, object=o, selected_objects=[o], selected_editable_objects=[o]):
                bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
                bpy.context.scene.tool_settings.use_uv_select_sync = True
                bpy.ops.uv.select_all(action='DESELECT'); bpy.ops.uv.select_overlap()
                bpy.ops.object.mode_set(mode='OBJECT')
            break
    break
sel = [p for p in o.data.polygons if p.select]
print('faces sobrepostas', len(sel), [tuple(round(c,3) for c in p.center) for p in sel[:8]])
