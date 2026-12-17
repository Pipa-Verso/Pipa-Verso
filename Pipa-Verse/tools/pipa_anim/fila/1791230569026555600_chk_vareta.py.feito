import bpy, re
from mathutils import Vector
sc = bpy.context.scene; C = bpy.data.objects["Default"]; K = bpy.data.objects["pipa_planar"]
nomes = {g.index: re.sub(r"Twist\d", "", g.name.replace("Bind", "")) for g in C.vertex_groups}
lados = {l: [v.index for v in C.data.vertices if v.groups and nomes[max(v.groups, key=lambda x: x.weight).group].startswith(l + "Hand")] for l in ("Left", "Right")}
R = 0.016 * 1.3 / 2; YC = 0.08 * 1.3; GAP = R
for fr in (0, 15, 30):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get(); me = C.evaluated_get(dg).to_mesh(); M = C.matrix_world; inv = K.matrix_world.inverted()
    out = []
    for l, ids in lados.items():
        ds = [(Vector(((inv @ (M @ me.vertices[i].co)).y - YC, (inv @ (M @ me.vertices[i].co)).z + GAP))).length - R for i in ids]
        out.append(f"{l}: pele mais perto {min(ds)*1000:.1f} mm, a <2 mm: {sum(0 <= x < 0.002 for x in ds)}, dentro: {sum(x < 0 for x in ds)}")
    C.evaluated_get(dg).to_mesh_clear(); print(fr, " | ".join(out))
