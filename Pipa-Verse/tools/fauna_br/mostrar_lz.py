import bpy, math
from mathutils import Vector, Euler
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\lzG.py", encoding="utf-8").read())
arm.hide_set(True)
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); sp = area.spaces[0]; r3 = sp.region_3d
r3.view_location = Vector((0, 0, 0.2)); r3.view_distance = 2.6; r3.view_rotation = Euler((math.radians(65), 0, math.radians(-120))).to_quaternion(); sp.shading.type = 'MATERIAL'
print("pose de lado na tela")
