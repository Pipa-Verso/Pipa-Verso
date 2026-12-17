import bpy, math
from mathutils import Vector, Euler
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
r3 = area.spaces[0].region_3d; area.spaces[0].shading.type = 'MATERIAL'
r3.view_location = Vector((-7.0, 55.6, 2.0)); r3.view_rotation = Euler((math.radians(84), 0, math.radians(195))).to_quaternion(); r3.view_distance = 14
bpy.ops.wm.save_mainfile(); print("salvo", bpy.data.filepath)
