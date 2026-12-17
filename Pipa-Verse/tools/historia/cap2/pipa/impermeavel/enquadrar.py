import bpy
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces[0]; sp.shading.type = 'MATERIAL'; sp.shading.use_scene_lights = True; sp.shading.use_scene_world = True
            sp.show_region_ui = False; sp.show_region_toolbar = False; sp.overlay.show_overlays = False
            r3 = sp.region_3d; r3.view_perspective = 'PERSP'
            reg = [r for r in a.regions if r.type == 'WINDOW'][0]
            bpy.ops.object.select_all(action='DESELECT')
            for o in bpy.data.objects:
                if o.type == 'MESH' and ('_papel' in o.name) and not o.name.startswith('Raia_etapa'): o.select_set(True)
            with bpy.context.temp_override(window=w, area=a, region=reg):
                bpy.ops.view3d.view_axis(type='FRONT'); bpy.ops.view3d.view_selected()
            bpy.ops.object.select_all(action='DESELECT')
            print("area", a.width, a.height)
bpy.ops.wm.save_mainfile()
