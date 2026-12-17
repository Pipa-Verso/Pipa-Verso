import bpy, math
from mathutils import Vector
dg = bpy.context.evaluated_depsgraph_get()
for T in ("T2", "T6", "T10", "T1"):
    r = bpy.data.objects[f"Elevador_{T}"]; M = r.matrix_world
    o = M @ Vector((0, 3.0, 2.0)); d = (M.to_3x3() @ Vector((0, -1, 0))).normalized()
    hits = []
    for i in range(4):
        ok, loc, n, idx, ob, _ = bpy.context.scene.ray_cast(dg, o, d)
        if not ok: break
        hits.append((ob.name, round((Mi := M.inverted() @ loc).y, 2)))
        o = loc + d * 0.01
    # largura do pilar: varre em u
    lado = []
    for u in [x * 0.1 for x in range(-15, 16)]:
        ok, loc, n, idx, ob, _ = bpy.context.scene.ray_cast(dg, M @ Vector((u, 3.0, 2.0)), d)
        lado.append(ob.name[:14] if ok else "-")
    print(T, hits)
    print("   varredura u -1.5..1.5:", lado)
