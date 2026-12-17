# Mostra os 4 preparados lado a lado no viewport (só translação dos objetos de jogo; nada é exportado).
import bpy, math
from mathutils import Vector, Euler
xs = {"Capivara": -0.9, "Quati": -0.15, "Gamba": 0.4, "Tatu": 0.9}
for c in bpy.data.collections: c.hide_viewport = not c.name.endswith("_jogo")
for n, x in xs.items(): bpy.data.objects[n].location = (x, 0, 0)
win = bpy.context.window_manager.windows[0]
area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); sp = area.spaces[0]; r3 = sp.region_3d
r3.view_location = Vector((0, 0, 0.2)); r3.view_distance = 2.6; r3.view_rotation = Euler((math.radians(80), 0, math.radians(-30))).to_quaternion(); sp.shading.type = 'MATERIAL'; sp.clip_start = 0.01; sp.clip_end = 100
bpy.ops.wm.save_mainfile(); print("ok")
