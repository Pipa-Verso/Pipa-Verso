import bpy
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
G.animation_data.action = bpy.data.actions["subir_escada_mao_rapido"]
sc.frame_start = 0; sc.frame_end = 17; sc.render.fps = 30; sc.frame_set(0)   # 18 quadros únicos (o 18 = o 0): loop sem repetir quadro
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces.active; sp.overlay.show_overlays = True; sp.shading.type = 'SOLID'
            rv = sp.region_3d; hp = G.matrix_world @ G.pose.bones["Hips"].head
            rv.view_location = hp + Vector((0, 0, 0.2)); rv.view_distance = 3.6
            rv.view_rotation = Vector((0.9, -0.55, 0.25)).normalized().to_track_quat('Z', 'Y')
            with bpy.context.temp_override(window=w, area=a):
                if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
            break
bpy.ops.wm.save_mainfile()
print("tocando subir_escada_mao_rapido (0,6 s por ciclo)")
