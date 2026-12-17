import bpy, bmesh
C = bpy.data.objects["Digo_corpo"]
gi = {g.index: g.name for g in C.vertex_groups}
idx = {v.index for v in C.data.vertices if any(gi[g.group].startswith("LeftHand") and g.weight > 0.05 for g in v.groups)}
bm = bmesh.new(); bm.from_mesh(C.data); bm.verts.ensure_lookup_table()
vs = [bm.verts[i] for i in idx]
borda = sum(1 for v in vs for e in v.link_edges if e.is_boundary) // 2
nao_var = sum(1 for v in vs if not v.is_manifold)
from mathutils.kdtree import KDTree
kd = KDTree(len(vs)); [kd.insert(v.co, i) for i, v in enumerate(vs)]; kd.balance()
dup = sum(1 for v in vs if len(kd.find_range(v.co, 1e-5)) > 1)
ilhas = 0; vis = set()
for v in vs:
    if v.index in vis: continue
    ilhas += 1; pilha = [v]
    while pilha:
        x = pilha.pop()
        if x.index in vis: continue
        vis.add(x.index); pilha += [e.other_vert(x) for e in x.link_edges if e.other_vert(x).index in idx]
print("mão esquerda: vértices", len(vs), "arestas de borda", borda, "não-variedade", nao_var, "duplicados", dup, "ilhas", ilhas)
bm.free()
