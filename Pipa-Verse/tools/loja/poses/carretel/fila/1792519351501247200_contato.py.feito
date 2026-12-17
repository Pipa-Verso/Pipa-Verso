# mão×carretel na MALHA (mm, com sinal pela normal: − = dentro) e braço/mão×corpo, em quadros de amostra
import bpy, re
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene; M = bpy.data.objects["Default"]; car = bpy.data.objects["carretel_manivela"]
GR = {g.index: g.name for g in M.vertex_groups}
dono = {v.index: GR[max(v.groups, key=lambda x: x.weight).group] for v in M.data.vertices if v.groups}
res = {}
for fr in (0, 15, 30, 45):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    me = M.evaluated_get(dg).to_mesh(); W = M.matrix_world; vw = [W @ v.co for v in me.vertices]
    ec = car.evaluated_get(dg); mc = ec.to_mesh()
    bvh = BVHTree.FromPolygons([car.matrix_world @ v.co for v in mc.vertices], [tuple(p.vertices) for p in mc.polygons]); ec.to_mesh_clear()
    for l in ("Left", "Right"):
        idx = [i for i, n in dono.items() if n.startswith(l + "Hand")]
        dmin = 9; dentro = 0; perto = {}
        for i in idx:
            r = bvh.find_nearest(vw[i], 0.2)
            if r[0] is None: continue
            s = (vw[i] - r[0]).dot(r[1]); d = r[3] if s >= 0 else -r[3]
            dmin = min(dmin, d); dentro += d < -0.0005
            parte = re.sub(r"\d?Bind", "", dono[i].replace(l + "Hand", "")) or "palma"
            perto[parte] = min(perto.get(parte, 9), d)
        k = l
        res.setdefault(k, []).append((fr, round(dmin * 1000, 1), dentro, {p: round(v * 1000, 1) for p, v in sorted(perto.items())}))
    M.evaluated_get(dg).to_mesh_clear()
for k, v in res.items():
    for x in v: print(k, "q%02d" % x[0], "menor", x[1], "mm  vértices dentro", x[2], " por parte:", x[3])
