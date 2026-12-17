# teste robusto de "dentro": paridade de cruzamentos por raios em 3 direções (todas devem concordar) + menor distância à malha
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene; M = bpy.data.objects["Default"]; car = bpy.data.objects["carretel_manivela"]
GR = {g.index: g.name for g in M.vertex_groups}
dono = {v.index: GR[max(v.groups, key=lambda x: x.weight).group] for v in M.data.vertices if v.groups}
idx = {l: [i for i, n in dono.items() if n.startswith(l + "Hand")] for l in ("Left", "Right")}
DIRS = [Vector((0.31, 0.52, 0.79)).normalized(), Vector((-0.7, 0.2, -0.68)).normalized(), Vector((0.1, -0.95, 0.3)).normalized()]
def cruz(bvh, p, d):
    n = 0; o = p.copy()
    for _ in range(50):
        h = bvh.ray_cast(o, d, 1.0)
        if h[0] is None: break
        n += 1; o = h[0] + d * 1e-5
    return n
pior = {"Left": (9, None), "Right": (9, None)}; dentro_tot = 0
for fr in range(0, 60, 3):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    me = M.evaluated_get(dg).to_mesh(); W = M.matrix_world
    mc = car.evaluated_get(dg).to_mesh(); bvh = BVHTree.FromPolygons([car.matrix_world @ v.co for v in mc.vertices], [tuple(p.vertices) for p in mc.polygons])
    for l in ("Left", "Right"):
        for i in idx[l]:
            p = W @ me.vertices[i].co; r = bvh.find_nearest(p, 0.05)
            if r[0] is None: continue
            ins = all(cruz(bvh, p, d) % 2 == 1 for d in DIRS)
            d = -r[3] if ins else r[3]
            if ins: dentro_tot += 1; print("q", fr, l, dono[i], "DENTRO", round(r[3] * 1000, 1), "mm")
            if d < pior[l][0]: pior[l] = (d, fr, dono[i])
    M.evaluated_get(dg).to_mesh_clear()
print("menor distância mão×carretel (mm, − = dentro):", {k: (round(v[0]*1000, 1), v[1], v[2]) for k, v in pior.items()}, "vértices dentro:", dentro_tot)
