import bpy, collections
g = bpy.data.objects["Gato"]; arm = bpy.data.objects["Gato_rig"]; sc = bpy.context.scene
arm.animation_data.action = bpy.data.actions["andar"]
idx = [v.index for v in g.data.vertices if abs(v.co.x) < 0.06 and 0.08 < v.co.z < 0.18 and -0.11 < v.co.y < 0.10]
rest = {i: g.data.vertices[i].co.copy() for i in idx}
sc.frame_set(9); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
# deslocamento em relação ao vizinho médio (rasgo/lasca = vértice que se afasta dos vizinhos)
import bmesh; bm = bmesh.new(); bm.from_mesh(g.data); viz = {v.index: [e.other_vert(v).index for e in v.link_edges] for v in bm.verts}; bm.free()
ruins = []
for i in idx:
    p = me.vertices[i].co; nb = viz[i]
    if not nb: continue
    m = sum((me.vertices[j].co for j in nb), p * 0) / len(nb); m0 = sum((g.data.vertices[j].co for j in nb), rest[i] * 0) / len(nb)
    desvio = ((p - m) - (rest[i] - m0)).length
    ruins.append((desvio, i))
ruins.sort(reverse=True)
for d, i in ruins[:12]:
    v = g.data.vertices[i]
    print(f"v{i} desvio {d*1000:.1f} mm repouso {tuple(round(x,3) for x in v.co)} pesos", {g.vertex_groups[x.group].name: round(x.weight, 2) for x in v.groups})
g.evaluated_get(dg).to_mesh_clear()
