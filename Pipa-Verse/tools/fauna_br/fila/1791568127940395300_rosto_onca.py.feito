# Orelhas (pesos copiados do modelo original por proximidade) e olhos (ilhas soltas, 100% no osso do olho) no Onca_rig.
import bpy, bmesh
from mathutils import Vector, kdtree
sc = bpy.context.scene; g = bpy.data.objects["Onca"]; arm = bpy.data.objects["Onca_rig"]; g0 = bpy.data.objects["mesh_0"]; o43 = bpy.data.objects["Object_43"]
cols = list(bpy.data.collections); vis = {c.name: c.hide_viewport for c in cols}
for c in cols: c.hide_viewport = c.name not in ("Onca", "Onca_jogo")
sc.frame_set(0); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
ws = []
for src in (g0, o43):
    me = src.evaluated_get(dg).to_mesh(); ws += [src.matrix_world @ v.co for v in me.vertices]; src.evaluated_get(dg).to_mesh_clear()
zmin = min(w.z for w in ws); pe = [w for w in ws if w.z < zmin + 0.008]; yc = (min(w.y for w in pe) + max(w.y for w in pe)) / 2; xc = (min(w.x for w in ws) + max(w.x for w in ws)) / 2
T = lambda p: (p - Vector((xc, yc, zmin))) * 3.2
me = g0.evaluated_get(dg).to_mesh(); P0 = [T(g0.matrix_world @ v.co) for v in me.vertices]; g0.evaluated_get(dg).to_mesh_clear()
kd = kdtree.KDTree(len(P0))
for i, p in enumerate(P0): kd.insert(p, i)
kd.balance()
OREL = {"orelha.E": "PantherRibcageBone001Bone001Bone001Bone008_25", "orelha.D": "PantherRibcageBone001Bone001Bone001Bone009_26"}
gi = {k: g0.vertex_groups[v].index for k, v in OREL.items()}
# ---- ossos novos
for c in cols: c.hide_viewport = vis[c.name]
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca_jogo")
arm.hide_set(False); bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = arm; arm.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); eb = arm.data.edit_bones
for n in ("orelha.E", "orelha.D", "olho.E", "olho.D"):
    if n in eb: eb.remove(eb[n])
for n, h, t in (("orelha.E", (0.091, -0.611, 0.724), (0.186, -0.627, 0.83)), ("orelha.D", (-0.123, -0.602, 0.75), (-0.19, -0.612, 0.876))):
    b = eb.new(n); b.head = Vector(h); b.tail = Vector(t); b.parent = eb["cabeca"]; b.use_connect = False; b.align_roll(Vector((0, -1, 0)))
bm = bmesh.new(); bm.from_mesh(g.data); vis_ = set(); ilhas = []
for v in bm.verts:
    if v.index in vis_: continue
    p = [v]; il = []
    while p:
        a = p.pop()
        if a.index in vis_: continue
        vis_.add(a.index); il.append(a.index); p += [e.other_vert(a) for e in a.link_edges]
    ilhas.append(il)
bm.free(); olhos = sorted([i for i in ilhas if 200 < len(i) < 400], key=lambda il: sum(g.data.vertices[k].co.x for k in il))
OLHO = {}
for nome, il in (("olho.D", olhos[0]), ("olho.E", olhos[1])):
    c = sum((g.data.vertices[k].co for k in il), Vector()) / len(il); OLHO[nome] = il
    b = eb.new(nome); b.head = c; b.tail = c + Vector((0, -0.03, 0)); b.parent = eb["cabeca"]; b.use_connect = False; b.roll = 0
    print(nome, "centro", tuple(round(x, 3) for x in c), len(il), "vértices")
bpy.ops.object.mode_set(mode='OBJECT')
# ---- pesos
vg = {x.name: x for x in g.vertex_groups}
for n in ("orelha.E", "orelha.D", "olho.E", "olho.D"):
    if n not in vg: vg[n] = g.vertex_groups.new(name=n)
todos = [v.index for v in g.data.vertices]
for n in ('olho.E', 'olho.D', 'orelha.E', 'orelha.D'): vg[n].remove(todos)
for nome, il in OLHO.items():
    for k in il:
        for x in list(g.data.vertices[k].groups): g.vertex_groups[x.group].remove([k])
        vg[nome].add([k], 1.0, 'REPLACE')
nor = 0
for n in ('orelha.E', 'orelha.D'):
    vg[n].remove([v.index for v in g.data.vertices])
for v in g.data.vertices:
    if v.co.y > -0.50 or v.co.z < 0.62: continue
    co, idx, d = kd.find(v.co)
    if d > 0.01: continue
    w0 = {k: next((x.weight for x in g0.data.vertices[idx].groups if x.group == gidx), 0.0) for k, gidx in gi.items()}
    for k, w in w0.items():
        b = arm.data.bones[k]; a_, b_ = b.head_local, b.tail_local; ab = b_ - a_; tt = max(0, min(1, (v.co - a_).dot(ab) / ab.length_squared)); dd = (a_ + ab * tt - v.co).length
        w = w * max(0.0, min(1.0, (0.075 - dd) / 0.03)) * max(0.0, min(1.0, (v.co.z - 0.66) / 0.04))   # só perto da orelha
        if w < 0.02: continue
        ws_ = {g.vertex_groups[x.group].name: x.weight for x in v.groups}; s_out = sum(ws_.values())
        for n2 in ws_: vg[n2].add([v.index], ws_[n2] * (1 - w) / max(1e-6, s_out), 'REPLACE')
        vg[k].add([v.index], w, 'REPLACE'); nor += 1
print("pontos de orelha:", nor); bpy.ops.wm.save_mainfile()
