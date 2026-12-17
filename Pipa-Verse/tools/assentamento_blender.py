# Relatorio de assentamento (03/10/2026): vasos, postes e caixas d'agua flutuando/enterrados (raio contra toda a cidade),
# postes/vasos dentro de bloco, morro acima do asfalto na avenida. Roda via tools/bl.sh. Nao altera nada.
import bpy, json, os, math, time, collections
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

T0 = time.time(); T = r"D:\Pipa Verse\Pipa-Verse\tools"
vl = bpy.context.view_layer; vl.update(); dg = bpy.context.evaluated_depsgraph_get()
excl = set()


def walk(l):
    if l.exclude: excl.add(l.collection.name)
    for c in l.children: walk(c)


walk(vl.layer_collection)
MOVEIS = ("PlantaGLB", "PosteGLB", "CaixaGLB", "Mata", "AbGLB")
suporte = [o for o in bpy.data.objects if o.type == 'MESH' and len(o.data.polygons) and not any(c.name in excl for c in o.users_collection)
           and not o.data.name.startswith(MOVEIS) and not o.name.startswith(("Fios_", "Ramal_", "Vaso_")) and not (o.parent and o.parent.name == "Mata")]
# BVH unico em espaco de mundo
vs = []; fs = []; base = 0
for o in suporte:
    me = o.data; M = o.matrix_world; n = len(me.vertices)
    co = np.empty(n * 3, np.float32); me.vertices.foreach_get("co", co); W = co.reshape(-1, 3) @ np.array(M)[:3, :3].T + np.array(M)[:3, 3]
    vs.extend(map(tuple, W)); me.calc_loop_triangles(); tl = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get("vertices", tl)
    fs.extend((tl.reshape(-1, 3) + base).tolist()); base += n
bvh = BVHTree.FromPolygons(vs, fs); print("BVH:", len(fs), "tris", f"({time.time()-T0:.0f}s)")
cub = json.load(open(os.path.join(T, "cuboides_unity.json"), encoding="utf-8")); nomes = {c["n"]: i for i, c in enumerate(cub)}
dono = {}
for o in bpy.data.objects:
    bj = o.get("blocos_json")
    if bj:
        for b in json.loads(bj):
            if b["n"] in nomes: cub[nomes[b["n"]]] = b
            else: nomes[b["n"]] = len(cub); cub.append(b)
            dono[b["n"]] = o.name
    bl = o.get("blocos")
    if bl and not bj:
        for n in bl.split(","): dono[n] = o.name
BX = np.array([[c["x"], c["z"], c["y"], c["sx"], c["sz"], c["sy"], math.radians(c["yaw"])] for c in cub])


def blocos_em(p, margem=0.0):
    dx = p[0] - BX[:, 0]; dy = p[1] - BX[:, 1]; a = BX[:, 6]
    lx = dx * np.cos(a) - dy * np.sin(a); ly = dx * np.sin(a) + dy * np.cos(a)
    ok = (np.abs(lx) <= BX[:, 3] / 2 + margem) & (np.abs(ly) <= BX[:, 4] / 2 + margem) & (p[2] >= BX[:, 2] - BX[:, 5] / 2) & (p[2] <= BX[:, 2] + BX[:, 5] / 2)
    return np.nonzero(ok)[0]


def chao_sob(x, y, z_topo, raio=0.15):
    """maior altura de superficie abaixo de z_topo nos 5 pontos (centro + 4 em volta)"""
    best = None
    for dx, dy in ((0, 0), (raio, 0), (-raio, 0), (0, raio), (0, -raio)):
        h = bvh.ray_cast(Vector((x + dx, y + dy, z_topo)), Vector((0, 0, -1)), 60)
        if h[0] is not None and (best is None or h[0].z > best): best = h[0].z
    return best


rel = {"flutuando": [], "enterrado": [], "dentro_bloco": []}
def grupo_bounds(ob):
    ms = [ob] if ob.type == 'MESH' else [c for c in ob.children_recursive if c.type == 'MESH']
    pts = [ob.matrix_world @ Vector(c) for o in ms for c in o.bound_box] if ob.type == 'MESH' else [o.matrix_world @ Vector(c) for o in ms for c in o.bound_box]
    return min(p.x for p in pts), max(p.x for p in pts), min(p.y for p in pts), max(p.y for p in pts), min(p.z for p in pts), max(p.z for p in pts)


itens = []
for o in bpy.data.objects:
    if any(c.name in excl for c in o.users_collection): continue
    if o.type == 'EMPTY' and o.name.startswith("Vaso_") and any(c.type == 'MESH' for c in o.children): itens.append(("vaso", o))
    elif o.type == 'MESH' and o.data.name.startswith("PosteGLB"): itens.append(("poste", o))
    elif o.type == 'MESH' and o.data.name.startswith("CaixaGLB"): itens.append(("caixa", o))
for tipo, o in itens:
    x0, x1, y0, y1, z0, z1 = grupo_bounds(o); cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    raio = 0.12 if tipo != "caixa" else max(0.3, (x1 - x0) * 0.35)
    ch = chao_sob(cx, cy, z0 + 0.25, raio)
    casa = o.parent.name if o.parent and o.parent.name.startswith("Casa_G") else None
    if ch is None: rel["flutuando"].append({"obj": o.name, "tipo": tipo, "casa": casa, "x": round(cx, 1), "y": round(cy, 1), "z": round(z0, 2), "folga": None}); continue
    if z0 - ch > 0.12: rel["flutuando"].append({"obj": o.name, "tipo": tipo, "casa": casa, "x": round(cx, 1), "y": round(cy, 1), "z": round(z0, 2), "folga": round(z0 - ch, 2)})
    if ch - z0 > 0.25: rel["enterrado"].append({"obj": o.name, "tipo": tipo, "casa": casa, "x": round(cx, 1), "y": round(cy, 1), "z": round(z0, 2), "prof": round(ch - z0, 2)})
    if tipo in ("vaso", "poste"):
        ids = [i for i in blocos_em((cx, cy, z0 + 0.5)) if cub[i]["y"] + cub[i]["sy"] / 2 > z0 + 0.6]
        if ids: rel["dentro_bloco"].append({"obj": o.name, "tipo": tipo, "x": round(cx, 1), "y": round(cy, 1), "z": round(z0, 2), "bloco": cub[ids[0]]["n"], "casa": dono.get(cub[ids[0]]["n"])})
print("itens:", len(itens), "| flutuando:", len(rel["flutuando"]), "enterrados:", len(rel["enterrado"]), "dentro de bloco:", len(rel["dentro_bloco"]), f"({time.time()-T0:.0f}s)")
for k in rel:
    print("==", k)
    for r in rel[k][:40]: print("  ", r)
# morro x asfalto (avenida Y 56..74): vertices do morro acima da superficie do asfalto/calcada
mo = bpy.data.objects["Morro_miolo"]; me = mo.data; n = len(me.vertices); co = np.empty(n * 3, np.float32); me.vertices.foreach_get("co", co); W = co.reshape(-1, 3) @ np.array(mo.matrix_world)[:3, :3].T + np.array(mo.matrix_world)[:3, 3]
sel = (W[:, 0] > -86) & (W[:, 0] < 86) & (W[:, 1] > 57.5) & (W[:, 1] < 72.5)
acima = 0; dmax = 0
for i in np.nonzero(sel)[0][::7]:
    h = bvh.ray_cast(Vector((W[i, 0], W[i, 1], 5.0)), Vector((0, 0, -1)), 10)
    if h[0] is not None and W[i, 2] > h[0].z - 0.005: acima += 1; dmax = max(dmax, W[i, 2] - h[0].z)
print(f"morro na avenida: vertices amostrados {len(np.nonzero(sel)[0][::7])}, acima/encostado no asfalto: {acima}, max {dmax:.3f} m; z do morro na faixa: {W[sel,2].min():.3f}..{W[sel,2].max():.3f}")
json.dump(rel, open(os.path.join(T, "fila_blender", "assentamento.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
