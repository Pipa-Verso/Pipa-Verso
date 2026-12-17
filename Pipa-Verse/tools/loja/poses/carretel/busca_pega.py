# busca da pegada de força: (dp, dy, escala das curvas) por mão, medida na MALHA: 0 vértices dentro, pontas encostadas
import bpy, math, json
from mathutils import Vector
from mathutils.bvhtree import BVHTree
p = r"D:\Pipa Verse\Pipa-Verse\tools\loja\poses\carretel\segurar_carretel.py"
gl = {"bpy": bpy, "__name__": "x", "SO_DEFINIR": True}
try: exec(compile(open(p, encoding="utf-8").read(), p, "exec"), gl)
except RuntimeError as e: assert str(e) == "SO_DEFINIR"
G = gl["G"]; car = gl["car"]; PEGA = gl["PEGA"]
G.animation_data.action = None
if car.animation_data: car.animation_data.action = None
M = bpy.data.objects["Default"]; GR = {g.index: g.name for g in M.vertex_groups}
dono = {v.index: GR[max(v.groups, key=lambda x: x.weight).group] for v in M.data.vertices if v.groups}
DIRS = [Vector((0.31, 0.52, 0.79)).normalized(), Vector((-0.7, 0.2, -0.68)).normalized(), Vector((0.1, -0.95, 0.3)).normalized()]
def cruz(bvh, q, d):
    n = 0; o = q.copy()
    for _ in range(40):
        h = bvh.ray_cast(o, d, 1.0)
        if h[0] is None: break
        n += 1; o = h[0] + d * 1e-5
    return n
def medir(l):
    C, _ = gl["pose"](0); car.matrix_world = gl["mat_carretel"](C); bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get(); me = M.evaluated_get(dg).to_mesh(); W = M.matrix_world
    mc = car.evaluated_get(dg).to_mesh(); bvh = BVHTree.FromPolygons([car.matrix_world @ v.co for v in mc.vertices], [tuple(pg.vertices) for pg in mc.polygons])
    dentro = 0; ponta = {}; menor = 9
    for i, n in dono.items():
        if not n.startswith(l + "Hand"): continue
        q = W @ me.vertices[i].co; r = bvh.find_nearest(q, 0.08)
        if r[0] is None: continue
        if r[3] < 0.004 and all(cruz(bvh, q, d) % 2 for d in DIRS): dentro += 1
        menor = min(menor, r[3])
        for d in ("Index", "Middle", "Ring", "Pinky", "Thumb"):
            if n.startswith(f"{l}Hand{d}"): ponta[d] = min(ponta.get(d, 9), r[3])
    M.evaluated_get(dg).to_mesh_clear()
    return dentro, {k: round(v * 1000, 1) for k, v in ponta.items()}, round(menor * 1000, 1)
res = {}
for l in ("Left", "Right"):
    melhor = None
    for esc in (1.0, 1.15, 1.3, 1.45):
        for dp in (0.026, 0.029, 0.032, 0.035, 0.038):
            for dy in (-0.005, 0.0, 0.006, 0.012):
                PEGA[l] = (dp, dy, esc)
                dentro, pt, mn = medir(l)
                if dentro: continue
                nota = pt.get("Index", 9) + pt.get("Middle", 9) + pt.get("Ring", 9) + 0.3 * pt.get("Pinky", 9) + 0.5 * pt.get("Thumb", 9)
                if melhor is None or nota < melhor[0]: melhor = (nota, (dp, dy, esc), pt, mn)
    if melhor is None: print(l, "NENHUMA sem atravessar"); continue
    PEGA[l] = melhor[1]; res[l] = melhor
    print(l, "melhor", melhor)
json.dump({l: res[l][1] for l in res}, open(p.replace("segurar_carretel.py", "pega.json"), "w"))
