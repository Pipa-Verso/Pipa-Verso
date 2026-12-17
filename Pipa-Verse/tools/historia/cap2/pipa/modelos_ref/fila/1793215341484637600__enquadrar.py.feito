import bpy
from mathutils import Quaternion
import math
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces[0]; r3 = sp.region_3d
            sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_extras = False
            r3.view_perspective = 'PERSP'
            r3.view_rotation = Quaternion((1, 0, 0), math.radians(90))
            reg = [r for r in a.regions if r.type == 'WINDOW'][0]
            with bpy.context.temp_override(window=w, area=a, region=reg):
                bpy.ops.object.select_all(action='DESELECT'); bpy.ops.view3d.view_all(center=False)
bpy.ops.wm.save_mainfile()
print("enquadrado")
