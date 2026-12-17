import bpy
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
G.animation_data.action = bpy.data.actions["guardar_pipa"]
bpy.data.objects["pipa_planar"].hide_set(True); bpy.data.objects["pipa_pegar"].hide_set(True); bpy.data.objects["pipa_guardar"].hide_set(False)
sc.frame_start = 0; sc.frame_end = 44; sc.frame_set(0)
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True
O = G.matrix_world.translation.copy(); O.z = 0
rv.view_location = O + Vector((0, 0, 1.2)); rv.view_distance = 4.0; rv.view_perspective = 'PERSP'
rv.view_rotation = Vector((-0.9, 0.7, 0.3)).normalized().to_track_quat('Z', 'Y')
for o in bpy.context.selected_objects: o.select_set(False)
if not bpy.context.screen.is_animation_playing:
    with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_play()
print("tocando guardar")
