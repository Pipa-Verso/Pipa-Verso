import bpy
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces[0]; sp.shading.type = 'MATERIAL'; sp.shading.use_scene_lights = True; sp.shading.use_scene_world = True
            sp.show_region_ui = False; sp.show_region_toolbar = False; sp.overlay.show_overlays = False
            sp.region_3d.view_perspective = 'CAMERA'
            with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0]):
                bpy.ops.view3d.view_center_camera()
bpy.ops.wm.save_mainfile()
print(bpy.data.filepath)
