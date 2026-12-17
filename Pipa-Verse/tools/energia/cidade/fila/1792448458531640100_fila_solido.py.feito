import bpy, math
from mathutils import Vector, Euler
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces.active; sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'; sp.overlay.show_overlays = True
            r3 = sp.region_3d; r3.view_location = Vector((880, 620, 15)); r3.view_distance = 200
            r3.view_rotation = Euler((math.radians(68), 0, math.radians(160))).to_quaternion()
