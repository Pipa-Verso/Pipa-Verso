import bpy, math
from mathutils import Vector, Euler
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type != 'VIEW_3D': continue
        sp = a.spaces.active; sp.shading.type = 'MATERIAL'
        r3 = sp.region_3d; r3.view_perspective = 'PERSP'
        r3.view_location = Vector((740.0, -95.0, 3.0)); r3.view_distance = 120
        r3.view_rotation = Euler((math.radians(55), 0, math.radians(0))).to_quaternion()
print("ok")
