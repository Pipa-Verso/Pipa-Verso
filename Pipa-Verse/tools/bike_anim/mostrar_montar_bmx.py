import bpy
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
for cor in ("Vermelha", "Lilas", "Preta"):
    r = bpy.data.objects["BMX_" + cor]; r.hide_set(True)
    for o in r.children: o.hide_set(True)
G.animation_data.action = bpy.data.actions["montar_bmx"]; R0 = bpy.data.objects["BMX_Azul"]; R0.animation_data.action = bpy.data.actions["montar_bmx_bike"]
sc.frame_start = 0; sc.frame_end = 45; sc.frame_set(0)
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True
O = G.matrix_world.translation.copy(); O.z = 0
rv.view_location = O + Vector((0, -0.1, 0.6)); rv.view_distance = 3.2; rv.view_perspective = 'PERSP'
rv.view_rotation = Vector((1.0, -0.45, 0.25)).normalized().to_track_quat('Z', 'Y')
if not bpy.context.screen.is_animation_playing:
    with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_play()
print("tocando montar_bmx")
