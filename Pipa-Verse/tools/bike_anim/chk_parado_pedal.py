import bpy, math
from mathutils import Vector
pl = bpy.data.objects["Pendal_Left"]; pr = bpy.data.objects["Pendal_R"]; O = bpy.data.objects["Genies"].matrix_world.translation
for o in (pl, pr):
    cs = [o.matrix_world @ Vector(c) for c in o.bound_box]; c = sum(cs, Vector()) / 8
    print(o.name, "centro", tuple(round(a - b, 3) for a, b in zip(c, O)))
