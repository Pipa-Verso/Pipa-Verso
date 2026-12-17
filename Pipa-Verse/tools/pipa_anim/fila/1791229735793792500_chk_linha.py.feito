# distância da linha (eixo) à pele da mão: deve encostar (0 a 5 mm) sem entrar
import bpy, re
from mathutils import Vector
sc = bpy.context.scene; C = bpy.data.objects["Default"]; cab = bpy.data.objects["cabresto_planar"]
nomes = {g.index: re.sub(r"Twist\d", "", g.name.replace("Bind", "")) for g in C.vertex_groups}
lados = {l: [v.index for v in C.data.vertices if v.groups and nomes[max(v.groups, key=lambda x: x.weight).group].startswith(l + "Hand")] for l in ("Left", "Right")}
for fr in (0, 15, 30, 45):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get(); me = C.evaluated_get(dg).to_mesh(); M = C.matrix_world
    sp = cab.data.splines[1]; a = Vector(sp.points[0].co[:3]); b = Vector(sp.points[1].co[:3]); d = (b - a).normalized()
    out = []
    for l, ids in lados.items():
        ds = []
        for i in ids:
            p = M @ me.vertices[i].co; v = p - a; t = v.dot(d)
            if 0 <= t <= (b - a).length: ds.append((v - d * t).length - 0.004)
        out.append(f"{l}: pele mais perto {min(ds)*1000:.1f} mm, vértices a <3 mm: {sum(x < 0.003 for x in ds)}, dentro: {sum(x < 0 for x in ds)}")
    C.evaluated_get(dg).to_mesh_clear(); print(fr, " | ".join(out))
