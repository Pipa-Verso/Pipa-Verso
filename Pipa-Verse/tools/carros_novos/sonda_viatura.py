import bpy, numpy as np
raiz = bpy.data.objects["Veiculo_Viatura"]
N = 512
cob = np.zeros((N, N), np.int32); lado = np.zeros((N, N), np.int8)
for o in raiz.children_recursive:
    if o.type != "MESH": continue
    ms = [m.name for m in o.data.materials if m]
    if not any("bodymat" in m for m in ms): continue
    me = o.data; uv = me.uv_layers.active.data
    nt = 0
    for p in me.polygons:
        if "bodymat" not in me.materials[p.material_index].name: continue
        nt += 1
        cx = sum((o.matrix_world @ me.vertices[v].co).x for v in p.vertices) / len(p.vertices)
        us = [uv[i].uv for i in p.loop_indices]
        c = sum((u.x for u in us)) / len(us), sum((u.y for u in us)) / len(us)
        i, j = int(min(max(c[1], 0), 0.999) * N), int(min(max(c[0], 0), 0.999) * N)
        s = 1 if cx > raiz.matrix_world.translation.x + 0.05 else (-1 if cx < raiz.matrix_world.translation.x - 0.05 else 0)
        if s and lado[i, j] and lado[i, j] != s: cob[i, j] += 1000
        if s: lado[i, j] = s
    print(o.name, ms, nt, "faces bodymat", "UV fora de [0,1]:", any(not (0 <= d.uv.x <= 1 and 0 <= d.uv.y <= 1) for d in uv))
print("texels com faces dos dois lados (espelhado):", int((cob >= 1000).sum()))
m = [m for m in bpy.data.materials if m.name.startswith("Urban10_bodymat.001")][0]
for n in m.node_tree.nodes:
    if n.type == "TEX_IMAGE": print(n.name, n.image.name, n.image.size[:], [l.to_socket.name for l in n.outputs[0].links])
