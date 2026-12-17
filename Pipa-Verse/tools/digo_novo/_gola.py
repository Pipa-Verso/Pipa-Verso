import bpy, numpy as np
M = bpy.data.objects["Digo_novo_malha"]; me = M.data; nv = len(me.vertices)
co = np.empty(nv * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3); W_ = np.array(M.matrix_world); co = co @ W_[:3, :3].T + W_[:3, 3]
img = bpy.data.images["Image_0"]; Wd, Hd = img.size; px = np.empty(Wd * Hd * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(Hd, Wd, 4)
uvl = np.empty(len(me.loops) * 2); me.uv_layers.active.data.foreach_get("uv", uvl); uvl = uvl.reshape(-1, 2)
lv = np.empty(len(me.loops), np.int64); me.loops.foreach_get("vertex_index", lv); uvv = np.zeros((nv, 2)); uvv[lv] = uvl
cx = np.clip((uvv[:, 0] % 1) * Wd, 0, Wd - 1).astype(int); cy = np.clip((uvv[:, 1] % 1) * Hd, 0, Hd - 1).astype(int)
rgb = px[cy, cx, :3]
h = M.vertex_groups["Head"].index
wh = np.zeros(nv)
for v in me.vertices:
    for g in v.groups:
        if g.group == h: wh[v.index] = g.weight
for nome, m in (("Head>=0.99, z<1.30", (wh >= 0.99) & (co[:, 2] < 1.30)), ("  e |x|>0.09", (wh >= 0.99) & (co[:, 2] < 1.30) & (np.abs(co[:, 0]) > 0.09))):
    print(nome, int(m.sum()), "rgb médio", rgb[m].mean(0).round(3) if m.any() else None, "z", np.percentile(co[m, 2], [5, 50, 95]).round(3) if m.any() else None, "y", np.percentile(co[m, 1], [5, 50, 95]).round(3) if m.any() else None)
m = (wh >= 0.99) & (co[:, 2] < 1.30) & (np.abs(co[:, 0]) > 0.09)
ver = (rgb[:, 0] > 0.25) & (rgb[:, 0] > 2 * rgb[:, 1])
print("  dos quais vermelhos (camiseta):", int((m & ver).sum()), " escuros:", int((m & ~ver).sum()))
