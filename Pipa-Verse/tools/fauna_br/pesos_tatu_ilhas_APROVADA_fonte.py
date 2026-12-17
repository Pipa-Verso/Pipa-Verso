# Depois dos pesos de calor: CASCO (ilha separada) só na coluna (pelve/lombar/torax/pescoco/rabo1), ORELHAS 100% cabeça. Corpo fica como está.
import bpy, bmesh
g = bpy.data.objects["Tatu"]; vg = {x.name: x for x in g.vertex_groups}
bm = bmesh.new(); bm.from_mesh(g.data); vis = set(); ilhas = []
for v in bm.verts:
    if v.index in vis: continue
    pilha = [v]; il = []
    while pilha:
        a = pilha.pop()
        if a.index in vis: continue
        vis.add(a.index); il.append(a.index); pilha += [e.other_vert(a) for e in a.link_edges]
    ilhas.append(il)
bm.free(); ilhas.sort(key=len, reverse=True)
casco = [i for i in ilhas if max(g.data.vertices[k].co.z for k in i) > 0.20 and len(i) > 1000][0]
orelhas = [i for i in ilhas if len(i) < 1000]
COL = ("pelve", "lombar", "torax")
def alvo(y): return "torax" if y < -0.20 else ("lombar" if y < -0.10 else "pelve")
for i in casco:
    v = g.data.vertices[i]; ws = {g.vertex_groups[x.group].name: x.weight for x in v.groups}
    keep = {k: w for k, w in ws.items() if k in COL}; s = sum(keep.values())
    if s < 1e-4: keep = {alvo(v.co.y): 1.0}; s = 1.0
    for k in ws:
        if k not in keep: vg[k].remove([i])
    for k, w in keep.items(): vg[k].add([i], w / s, 'REPLACE')
for il in orelhas:
    for i in il:
        for x in list(g.data.vertices[i].groups): g.vertex_groups[x.group].remove([i])
        vg["cabeca"].add([i], 1.0, 'REPLACE')
# suaviza só dentro do casco (3 passadas)
bm = bmesh.new(); bm.from_mesh(g.data); bm.verts.ensure_lookup_table(); S = set(casco)
viz = {i: [e.other_vert(bm.verts[i]).index for e in bm.verts[i].link_edges] for i in casco}; bm.free()
for _ in range(3):
    W = {i: {g.vertex_groups[x.group].name: x.weight for x in g.data.vertices[i].groups} for i in casco}
    for i in casco:
        acc = {k: w * 2 for k, w in W[i].items()}
        for j in viz[i]:
            for k, w in W[j].items(): acc[k] = acc.get(k, 0) + w
        s = sum(acc.values())
        for k, w in acc.items(): vg[k].add([i], w / s, 'REPLACE')
print("casco", len(casco), "vértices só na coluna | orelhas", sum(len(i) for i in orelhas), "na cabeça"); bpy.ops.wm.save_mainfile()
