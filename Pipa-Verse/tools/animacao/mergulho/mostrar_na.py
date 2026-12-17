import bpy
from mathutils import Vector
ACAO = "mergulho_na_agua"
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions[ACAO]
f0, f1 = map(int, bpy.data.actions[ACAO].frame_range); sc.frame_start, sc.frame_end = f0, f1; sc.frame_set(30); sc.render.fps = 30
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d; sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'; sp.overlay.show_overlays = True
hp = G.matrix_world @ G.pose.bones["Hips"].head
rv.view_location = hp + Vector((0, 0, -0.3)) + (G.matrix_world.to_3x3() @ Vector((0, -1.0, 0))); rv.view_distance = 5.5; rv.view_perspective = 'PERSP'
rv.view_rotation = Vector((1.0, -0.25, 0.12)).normalized().to_track_quat('Z', 'Y')
sc.frame_set(f0)
with bpy.context.temp_override(window=w, area=area):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
print("tocando", ACAO, f0, f1)
