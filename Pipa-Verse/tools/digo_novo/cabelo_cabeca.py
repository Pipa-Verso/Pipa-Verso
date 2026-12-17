# Cabelo (textura escura, acima do pescoço) 100% na cabeça, nas duas malhas (T e pose A), com transição curta na nuca.
import bpy, numpy as np
for nome in ("Digo_novo_malha", "Digo_novo_corpo"):
    M = bpy.data.objects[nome]; me = M.data; nv = len(me.vertices)
    base = bpy.data.objects["Digo_novo_malha"]
    co = np.empty(nv * 3); base.data.vertices.foreach_get("co", co); co = co.reshape(-1, 3); W_ = np.array(base.matrix_world); co = co @ W_[:3, :3].T + W_[:3, 3]
    img = bpy.data.images["Image_0"]; Wd, Hd = img.size; px = np.empty(Wd * Hd * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(Hd, Wd, 4)
    uvl = np.empty(len(me.loops) * 2); me.uv_layers.active.data.foreach_get("uv", uvl); uvl = uvl.reshape(-1, 2)
    lv = np.empty(len(me.loops), np.int64); me.loops.foreach_get("vertex_index", lv); uvv = np.zeros((nv, 2)); uvv[lv] = uvl
    cx = np.clip((uvv[:, 0] % 1) * Wd, 0, Wd - 1).astype(int); cy = np.clip((uvv[:, 1] % 1) * Hd, 0, Hd - 1).astype(int)
    lum = (px[cy, cx, :3] * np.array([0.2126, 0.7152, 0.0722])).sum(1)
    z = co[:, 2]
    cab = (lum < 0.17) & (z > 1.24) & (np.abs(co[:, 0]) < 0.17)
    nomes = [g.name for g in M.vertex_groups]; W = np.zeros((nv, len(nomes)))
    for v in me.vertices:
        for g in v.groups: W[v.index, g.group] = g.weight
    h = nomes.index("Head"); t = np.clip((z - 1.24) / 0.03, 0, 1) * cab
    W = W * (1 - t[:, None]); W[:, h] += t
    W /= np.maximum(W.sum(1, keepdims=True), 1e-9)
    for k, n in enumerate(nomes):
        g = M.vertex_groups[n]; g.remove(list(range(nv))); w = W[:, k]; idx = np.nonzero(w > 0.005)[0]
        for val in np.unique(np.round(w[idx], 3)): g.add(idx[np.round(w[idx], 3) == val].tolist(), float(val), 'REPLACE')
    print(nome, "vértices de cabelo na cabeça:", int(cab.sum()))
