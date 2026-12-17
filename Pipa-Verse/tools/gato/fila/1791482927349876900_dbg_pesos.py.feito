import bpy, collections
g = bpy.data.objects["Gato"]; arm = bpy.data.objects["Gato_rig"]
cont = collections.Counter(); somas = []
for v in g.data.vertices:
    if not v.groups: cont["(nenhum)"] += 1; continue
    x = max(v.groups, key=lambda e: e.weight); cont[g.vertex_groups[x.group].name] += 1; somas.append(sum(e.weight for e in v.groups))
print("osso dominante por vértice:", dict(cont.most_common()))
print("soma de pesos: mín %.3f méd %.3f" % (min(somas), sum(somas) / len(somas)))
vs = [v.co for v in g.data.vertices]
print("malha limites", [round(min(v[i] for v in vs), 3) for i in range(3)], [round(max(v[i] for v in vs), 3) for i in range(3)])
print("arm escala", tuple(arm.scale), "malha escala", tuple(g.scale), "pai", g.parent.name if g.parent else None)
b = arm.data.bones["torax"]; print("torax", tuple(round(x, 3) for x in b.head_local), tuple(round(x, 3) for x in b.tail_local))
print("faces", len(g.data.polygons), "arestas soltas?", sum(1 for e in g.data.edges if e.is_loose))
import bmesh; bm = bmesh.new(); bm.from_mesh(g.data); ilhas = 0; vis = set()
for v in bm.verts:
    if v.index in vis: continue
    ilhas += 1; pilha = [v]
    while pilha:
        a = pilha.pop()
        if a.index in vis: continue
        vis.add(a.index); pilha += [e.other_vert(a) for e in a.link_edges]
print("ilhas (partes soltas) na malha:", ilhas); bm.free()
