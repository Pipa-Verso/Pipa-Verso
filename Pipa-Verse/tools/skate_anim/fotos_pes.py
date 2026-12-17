import bpy, os
from mathutils import Vector
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene
G.animation_data.action = bpy.data.actions['xl_demo']; SK.animation_data.action = bpy.data.actions['xl_demo_skate']
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sc.render.resolution_x, sc.render.resolution_y = 500, 360
for q in (5, 90, 100, 130, 328, 333, 337, 341, 380):
    sc.frame_set(q); bpy.context.view_layer.update()
    c = (G.matrix_world @ G.pose.bones['LeftFoot'].head + G.matrix_world @ G.pose.bones['RightFoot'].head) / 2
    for nome, dv in (('lado', Vector((1, 0, 0.05))), ('frente', Vector((0.2, -1, 0.15)))):
        rv.view_location = c; rv.view_distance = 0.9; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images['Render Result'].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\fotos", f"pes_{nome}_{q:03d}.png"))
sp.overlay.show_overlays = True; print("ok")
