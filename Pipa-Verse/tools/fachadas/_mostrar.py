ALVO = (20.0, 56.5, 1.5)
import bpy, math
from mathutils import Vector, Euler
ALVO = Vector(globals().get("ALVO", (25.5, 55.5, 3.2)))
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces[0]; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; r3 = sp.region_3d
            r3.view_location = ALVO; r3.view_rotation = Euler((math.radians(80), 0, math.radians(195))).to_quaternion(); r3.view_distance = 13; r3.view_perspective = 'PERSP'
bpy.ops.wm.save_mainfile(); print("salvo e na tela")
