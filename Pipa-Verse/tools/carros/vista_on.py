import bpy
from mathutils import Vector
R = bpy.data.objects["Veiculo_Onibus"]; bpy.context.scene.frame_set(1)
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; rv = sp.region_3d
rv.view_location = R.matrix_world @ Vector((0, 0, 1.5)); rv.view_distance = 14; rv.view_rotation = Vector((-0.8, 0.5, 0.35)).normalized().to_track_quat('Z', 'Y')
