# BB: distorção da malha do braço/mão direitos (pele do adulto): razão de comprimento de aresta pose/repouso, por quadro
import bpy, json
ACAO = globals().get("ACAO", "segurar_foto_cima")
G = bpy.data.objects["Genies"]; sc = bpy.context.scene
AVM = [o for o in bpy.data.objects if o.name.startswith("AvatarJogo_") and o.type == 'MESH' and any(k in o.data.materials[0].name for k in ("pele",))]
def regiao(o):
    g = {vg.index: vg.name for vg in o.vertex_groups}; out = set()
    for v in o.data.vertices:
        if v.groups:
            n = g[max(v.groups, key=lambda x: x.weight).group]
            if n.startswith(("RightHand", "RightForeArm")): out.add(v.index)
    return out
dados = []
for o in AVM:
    for m in o.modifiers:
        if m.type in ('WELD', 'SUBSURF'): m.show_viewport = False
    R = regiao(o)
    ed = [e.vertices[:] for e in o.data.edges if e.vertices[0] in R and e.vertices[1] in R]
    dados.append((o, ed))
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
rest = []
for o, ed in dados:
    me = o.evaluated_get(dg).to_mesh(); rest.append([(me.vertices[a].co - me.vertices[b].co).length for a, b in ed]); o.evaluated_get(dg).to_mesh_clear()
act = bpy.data.actions[ACAO]; G.animation_data.action = act
if len(act.slots): G.animation_data.action_slot = act.slots[0]
f0, f1 = map(int, act.frame_range); pior = (0, 0, 9, 0)
for f in range(f0, f1 + 1, 2):
    sc.frame_set(f); dg = bpy.context.evaluated_depsgraph_get(); mx, mn = 0, 9
    for (o, ed), r0 in zip(dados, rest):
        me = o.evaluated_get(dg).to_mesh()
        for (a, b), l0 in zip(ed, r0):
            if l0 > 1e-5:
                k = (me.vertices[a].co - me.vertices[b].co).length / l0; mx = max(mx, k); mn = min(mn, k)
        o.evaluated_get(dg).to_mesh_clear()
    if mx > pior[1] or mn < pior[2]: pior = (f, max(mx, pior[1]), min(mn, pior[2]), len(ed))
import collections
print(ACAO, f0, f1, "arestas da pele do antebraço/mão direitos: esticamento máx %.2f×, encolhimento mín %.2f× (quadro %d)" % (pior[1], pior[2], pior[0]))
