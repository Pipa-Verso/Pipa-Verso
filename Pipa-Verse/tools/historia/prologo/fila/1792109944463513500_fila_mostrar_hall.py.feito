import bpy, math
from mathutils import Vector, Euler
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type != "VIEW_3D": continue
        s = a.spaces.active; s.shading.type = "MATERIAL"; s.overlay.show_overlays = True
        r = s.region_3d; r.view_perspective = "PERSP"; r.view_location = Vector((-1.0, 72.0, 2.0)); r.view_distance = 15.0
        r.view_rotation = Euler((math.radians(80), 0, 0), "XYZ").to_quaternion()
print("ok")
