import bpy, math
from mathutils import Vector, Matrix
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; C = bpy.data.objects["Default"]
G.animation_data.action = bpy.data.actions["pedalar"]
O = G.matrix_world.translation.copy(); O.z = 0
CENTRO = Vector((0, 0.025, 0.252)); PEDAL0 = {"Left": Vector((0.127, 0.027, 0.122)), "Right": Vector((-0.127, 0.023, 0.383))}
gr = {g.index: g.name for g in C.vertex_groups}
VPE = {l: [v.index for v in C.data.vertices if v.groups and gr[max(v.groups, key=lambda x: x.weight).group].startswith((l + "Foot", l + "Toe"))] for l in ("Left", "Right")}
for fr in (4, 12, 16):
    sc.frame_set(fr); th = 2 * math.pi * fr / 36
    dg = bpy.context.evaluated_depsgraph_get(); m = C.evaluated_get(dg).to_mesh(); M = C.matrix_world
    for l, pn in (("Left", "Pendal_Left"), ("Right", "Pendal_R")):
        c = O + CENTRO + Matrix.Rotation(th, 3, 'X') @ (PEDAL0[l] - CENTRO)
        po = bpy.data.objects[pn]; cs = [po.matrix_world @ Vector(k) for k in po.bound_box]; cc = sum(cs, Vector()) / 8; top = max(k.z for k in cs)
        pts = [M @ m.vertices[i].co for i in VPE[l]]
        a = [p.z for p in pts if abs(p.x - c.x) < 0.042 and abs(p.y - c.y) < 0.022]
        b = [p.z for p in pts if min(k.x for k in cs) <= p.x <= max(k.x for k in cs) and min(k.y for k in cs) <= p.y <= max(k.y for k in cs)]
        print(fr, l, "centro fórmula", tuple(round(v - o, 4) for v, o in zip(c, O)), "peça", tuple(round(v - o, 4) for v, o in zip(cc, O)), "topo peça", round(top - O.z, 4),
              "| janela fórmula", round((min(a) - (c.z + 0.0105)) * 1000, 1) if a else None, "| janela peça", round((min(b) - top) * 1000, 1) if b else None,
              "| bbox peça x", round(min(k.x for k in cs) - O.x, 3), round(max(k.x for k in cs) - O.x, 3), "y", round(min(k.y for k in cs) - O.y, 3), round(max(k.y for k in cs) - O.y, 3))
    C.evaluated_get(dg).to_mesh_clear()
