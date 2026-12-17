import bpy, math
from mathutils import Vector, Euler
win = bpy.context.window_manager.windows[0]
area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); sp = area.spaces[0]; r3 = sp.region_3d
r3.view_location = Vector((0, -0.05, 0.18)); r3.view_distance = 1.5; r3.view_rotation = Euler((math.radians(78), 0, math.radians(-30))).to_quaternion()
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.clip_start = 0.01; sp.clip_end = 100
bpy.ops.wm.save_mainfile(); print("ok")
