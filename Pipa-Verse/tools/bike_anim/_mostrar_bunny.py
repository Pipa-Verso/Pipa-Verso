import bpy
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
G.animation_data.action = bpy.data.actions["bmx_bunnyhop"]
bpy.data.objects["BMX_Azul"].animation_data.action = bpy.data.actions["bmx_bunnyhop_bike"]
sc.frame_start = 0; sc.frame_end = 41; sc.render.fps = 30; sc.frame_set(0)       # 42 q = 1,4 s a 30 q/s
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces.active; sp.overlay.show_overlays = True; sp.shading.type = 'SOLID'; rv = sp.region_3d
            rv.view_location = (G.matrix_world @ G.pose.bones['Hips'].head) + Vector((0, -0.2, -0.15)); rv.view_distance = 3.4
            rv.view_rotation = Vector((0.55, -0.8, 0.25)).normalized().to_track_quat('Z', 'Y')
            with bpy.context.temp_override(window=w, area=a):
                if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
            break
bpy.ops.wm.save_mainfile(); print("tocando bmx_bunnyhop (42 q, 30 q/s)")
