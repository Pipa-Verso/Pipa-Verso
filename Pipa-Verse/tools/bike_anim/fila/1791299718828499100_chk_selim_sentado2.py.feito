ACAO = "pedalar_sentado_bmx"
# corpo dentro do selim/canote da BMX azul (paridade de raios) em vários quadros de uma ação
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ACAO = globals().get("ACAO", "pedalar_bmx_APROVADA")
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions[ACAO]
C = bpy.data.objects["Default"]; R = bpy.data.objects["BMX_Azul"]
pecas = [o for o in R.children if o.name.startswith(("Seat", "Iron Bar"))]
f0, f1 = map(int, bpy.data.actions[ACAO].frame_range)
pior = (9, None)
for fr in range(f0, f1 + 1, 3):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    vs, fs = [], []
    for o in pecas:
        base = len(vs); vs += [o.matrix_world @ v.co for v in o.data.vertices]; fs += [tuple(base + i for i in p.vertices) for p in o.data.polygons]
    bvh = BVHTree.FromPolygons(vs, fs)
    gr = {g.index: g.name for g in C.vertex_groups}
    mc = C.evaluated_get(dg).to_mesh(); pts = [C.matrix_world @ v.co for v in mc.vertices]; donos = [gr[max(v.groups, key=lambda x: x.weight).group] if v.groups else '' for v in mc.vertices]; C.evaluated_get(dg).to_mesh_clear()
    dentro = 0; perto = 9; quem = {}
    for k_, p in enumerate(pts):
        h = bvh.find_nearest(p, 0.05)
        if h[0] is None: continue
        perto = min(perto, h[3])
        n = 0
        for d in (Vector((0, 0, 1)), Vector((0, 1, 0)), Vector((1, 0, 0))):
            c, o_ = 0, p.copy()
            for _ in range(12):
                hh = bvh.ray_cast(o_, d)
                if hh[0] is None: break
                c += 1; o_ = hh[0] + d * 1e-5
            n += c % 2
        if n >= 2: dentro += 1; quem[donos[k_]] = max(quem.get(donos[k_], 0), round(h[3] * 1000, 1))
    if perto < pior[0]: pior = (perto, fr)
    if dentro: print(fr, "dentro do selim:", dentro, quem)
print(ACAO, "menor distância corpo-selim", round(pior[0] * 1000, 1), "mm no quadro", pior[1])
