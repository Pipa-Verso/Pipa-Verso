import bpy
from mathutils import Vector, Quaternion
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; sp = a.spaces.active
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; rv = sp.region_3d
rv.view_perspective = 'ORTHO'; rv.view_location = Vector((397, 214, 0)); rv.view_distance = 1150; rv.view_rotation = Quaternion((1, 0, 0, 0))
bpy.ops.wm.save_mainfile()
