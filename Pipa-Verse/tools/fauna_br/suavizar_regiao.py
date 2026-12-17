# Suaviza os pesos (média com vizinhos) só numa região em volta das juntas dadas, N passadas; mantém sola e cabeça.
import bpy, bmesh
OBJ = globals().get("OBJ", "Onca"); g = bpy.data.objects[OBJ]; arm = bpy.data.objects[OBJ + "_rig"]; B = arm.data.bones
CENTROS = globals().get("CENTROS", [("braco.E", "head", 0.20), ("braco.D", "head", 0.20)]); N = globals().get("N", 10)
centros = [((B[b].head_local if q == "head" else B[b].tail_local), r) for b, q, r in CENTROS]
def ss(a, b, x): x = max(0, min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x)
peso_reg = {}
for v in g.data.vertices:
    f = max((ss(r, r * 0.5, (v.co - c).length) for c, r in centros), default=0)
    if v.co.z < 0.06: f = 0
    if f > 0: peso_reg[v.index] = f
bm = bmesh.new(); bm.from_mesh(g.data); bm.verts.ensure_lookup_table()
viz = {i: [e.other_vert(bm.verts[i]).index for e in bm.verts[i].link_edges] for i in peso_reg}; bm.free()
vg = {x.name: x for x in g.vertex_groups}
for _ in range(N):
    W = {}
    need = set(peso_reg) | {j for i in peso_reg for j in viz[i]}
    for i in need: W[i] = {g.vertex_groups[x.group].name: x.weight for x in g.data.vertices[i].groups}
    for i, f in peso_reg.items():
        acc = {}
        for j in viz[i]:
            for k, w in W[j].items(): acc[k] = acc.get(k, 0) + w
        n = len(viz[i]); media = {k: w / n for k, w in acc.items()}
        novo = {k: (1 - f) * W[i].get(k, 0) + f * media.get(k, 0) for k in set(W[i]) | set(media)}
        s = sum(novo.values())
        for k, w in novo.items():
            if w / s > 1e-4: vg[k].add([i], w / s, 'REPLACE')
            elif k in W[i]: vg[k].remove([i])
print("região suavizada:", len(peso_reg), "pontos,", N, "passadas"); bpy.ops.wm.save_mainfile()
