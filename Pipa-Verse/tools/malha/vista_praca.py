import bpy
from mathutils import Vector, Quaternion
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; rv = a.spaces.active.region_3d
rv.view_perspective = 'ORTHO'; rv.view_location = Vector((575, 30, 0)); rv.view_distance = 330; rv.view_rotation = Quaternion((1, 0, 0, 0))
bpy.ops.wm.save_mainfile()
