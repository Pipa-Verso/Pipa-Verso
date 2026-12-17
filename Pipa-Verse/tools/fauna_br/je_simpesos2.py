import bpy, re
from mathutils import Vector as V
from mathutils.kdtree import KDTree
GRAVAR = globals().get("GRAVAR", False)
col = bpy.data.collections["Jaguar"]; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; MW = arm.matrix_world
o = bpy.data.objects["Object_308"]; me = o.data
arm.data.pose_position = 'REST'; bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); p0 = [e.matrix_world @ v.co for v in e.data.vertices]
arm.data.pose_position = 'POSE'; bpy.context.view_layer.update()
cj = MW @ arm.data.bones["Jaw_M_042"].head_local; ch = MW @ arm.data.bones["Head_M_013"].head_local
print("jaw", tuple(round(x,4) for x in cj), "head", tuple(round(x,4) for x in ch))
L = MW @ arm.data.bones["UpLip_L_057"].head_local; R = MW @ arm.data.bones["UpLip_R_059"].head_local
x0 = (L.x + R.x) / 2; print("x0 pelos lábios", round(x0, 4), "L", tuple(round(x,3) for x in L), "R", tuple(round(x,3) for x in R))
kd = KDTree(len(p0))
for i, p in enumerate(p0): kd.insert(p, i)
kd.balance()
G = {g.name: g.index for g in o.vertex_groups}; base = {re.sub(r"_\d+$", "", n): n for n in G}
def esp(n):
    b = re.sub(r"_\d+$", "", n)
    if b.endswith("_L"): m = b[:-2] + "_R"
    elif b.endswith("_R"): m = b[:-2] + "_L"
    elif b.startswith("L_"): m = "R_" + b[2:]
    elif b.startswith("R_"): m = "L_" + b[2:]
    else: return n
    return base.get(m, n)
par = []; dd = []
for i, p in enumerate(p0):
    if p.x > x0 + 0.0003 and (p - cj).length < 0.014:
        q, j, d = kd.find(V((2 * x0 - p.x, p.y, p.z)))
        dd.append(d)
        if d < 0.00015: par.append((i, j))
dd.sort(); print("candidatos", len(dd), "pares", len(par), "dist mediana mm", round(dd[len(dd)//2]*10000, 2), "(mm reais)")
dif = []
for i, j in par:
    wi = {o.vertex_groups[g.group].name: g.weight for g in me.vertices[i].groups if g.weight > 0}
    wj = {esp(o.vertex_groups[g.group].name): g.weight for g in me.vertices[j].groups if g.weight > 0}
    dif.append((sum(abs(wi.get(n, 0) - wj.get(n, 0)) for n in set(wi) | set(wj)), i, j, wi, wj))
dif.sort(key=lambda t: -t[0])
print("pares com diferença > 0.1:", sum(1 for t in dif if t[0] > 0.1))
for t in dif[:5]: print(round(t[0], 2), tuple(round(x,3) for x in p0[t[1]]), {k: round(v,2) for k, v in t[3].items()}, "| espelho", {k: round(v,2) for k, v in t[4].items()})
if GRAVAR:
    for s, i, j, wi, wj in dif:
        if s < 0.02: continue
        m = {n: (wi.get(n, 0) + wj.get(n, 0)) / 2 for n in set(wi) | set(wj)}; t = sum(m.values()); m = {n: w / t for n, w in m.items()}
        for n in G: o.vertex_groups[n].remove([i, j])
        for n, w in m.items():
            if w > 1e-4: o.vertex_groups[n].add([i], w, 'REPLACE'); o.vertex_groups[esp(n)].add([j], w, 'REPLACE')
    print("gravado")
