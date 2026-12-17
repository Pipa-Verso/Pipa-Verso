import bpy
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
if bpy.context.screen.is_animation_playing:
    w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
    with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_cancel(restore_frame=False)
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
G.location.x = G.location.x + 0.0
bpy.context.view_layer.update()
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d; sp.shading.type = 'MATERIAL'
O = G.matrix_world.translation.copy(); O.z = 0
rv.view_location = O + Vector((-0.4, 0, 0.6)); rv.view_distance = 5.0; rv.view_perspective = 'PERSP'
rv.view_rotation = Vector((1.0, -0.6, 0.35)).normalized().to_track_quat('Z', 'Y')
print("ok")
