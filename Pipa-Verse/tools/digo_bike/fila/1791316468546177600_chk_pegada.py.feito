import bpy, math
from mathutils import Vector
N = bpy.data.objects["Digo_genies"]; C = bpy.data.objects["Digo_corpo"]; BMX = bpy.data.objects["BMX_Azul"]
bpy.context.scene.frame_set(0)
MAN = {"Left": Vector((0.206, -0.571, 0.920)), "Right": Vector((-0.201, -0.571, 0.921))}; R = 0.0216
E = (BMX.matrix_world.to_3x3() @ Vector((1, 0, 0))).normalized()
def de(p, c): v = p - c; return (v - E * v.dot(E)).length
dg = bpy.context.evaluated_depsgraph_get(); m = C.evaluated_get(dg).to_mesh(); gi = {g.index: g.name for g in C.vertex_groups}
for L in ("Left", "Right"):
    c = BMX.matrix_world @ MAN[L]
    for d in ("Thumb", "Index", "Middle", "Ring", "Pinky"):
        ang = [round(math.degrees(N.pose.bones[f"{L}Hand{d}{k}"].matrix_basis.to_euler().x)) for k in (1, 2, 3)]
        js = [round(de(N.matrix_world @ N.pose.bones[f"{L}Hand{d}{k}"].head, c) * 1000) for k in (1, 2, 3)] + [round(de(N.matrix_world @ N.pose.bones[f"{L}Hand{d}3"].tail, c) * 1000)]
        vs = [C.matrix_world @ m.vertices[v.index].co for v in C.data.vertices if v.groups and gi[max(v.groups, key=lambda x: x.weight).group].startswith(f"{L}Hand{d}")]
        print(L, d, "ang", ang, "juntas→eixo mm", js, "pele mín mm", round(min(de(p, c) for p in vs) * 1000) if vs else None)
    hv = [C.matrix_world @ m.vertices[v.index].co for v in C.data.vertices if v.groups and gi[max(v.groups, key=lambda x: x.weight).group] == f"{L}Hand"]
    print(L, "palma pele mín→eixo mm", round(min(de(p, c) for p in hv) * 1000), " raio manopla", R * 1000)
C.evaluated_get(dg).to_mesh_clear()
