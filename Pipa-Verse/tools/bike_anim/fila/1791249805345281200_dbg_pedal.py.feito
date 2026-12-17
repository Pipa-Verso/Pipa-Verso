import bpy, math
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
CENTRO = Vector((0, 0.025, 0.252)); R = 0.131
for fr in (0, 9, 14, 18, 27):
    sc.frame_set(fr); th = 2 * math.pi * fr / 36
    for l, pn, s, t in (("Left", "Pendal_Left", 1, th), ("Right", "Pendal_R", -1, th + math.pi)):
        po = bpy.data.objects[pn]; cs = [po.matrix_world @ Vector(c) for c in po.bound_box]; c = sum(cs, Vector()) / 8
        an = O + CENTRO + Vector((s * 0.127, R * math.sin(t), -R * math.cos(t)))
        print(fr, l, "peça", tuple(round(v - o, 3) for v, o in zip(c, O)), "fórmula", tuple(round(v - o, 3) for v, o in zip(an, O)), "dif mm", round((c - an).length * 1000, 1))
