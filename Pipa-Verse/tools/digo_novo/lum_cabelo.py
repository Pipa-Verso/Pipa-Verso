import bpy, numpy as np
N = bpy.data.objects["Digo_novo_malha"]; nv = len(N.data.vertices)
co = np.empty(nv * 3); N.data.vertices.foreach_get("co", co); co = co.reshape(-1, 3); M = np.array(N.matrix_world); co = co @ M[:3, :3].T + M[:3, 3]; x, y, z = co.T
img = bpy.data.images["Image_0"]; Wd, Hd = img.size; px = np.empty(Wd * Hd * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(Hd, Wd, 4)
uvl = np.empty(len(N.data.loops) * 2); N.data.uv_layers.active.data.foreach_get("uv", uvl); uvl = uvl.reshape(-1, 2)
lv = np.empty(len(N.data.loops), np.int64); N.data.loops.foreach_get("vertex_index", lv); uvv = np.zeros((nv, 2)); uvv[lv] = uvl
cx = np.clip((uvv[:, 0] % 1) * Wd, 0, Wd - 1).astype(int); cy = np.clip((uvv[:, 1] % 1) * Hd, 0, Hd - 1).astype(int)
lum = (px[cy, cx, :3] * np.array([0.2126, 0.7152, 0.0722])).sum(1)
for nome, m in (("nuca y>.06 z1.30-1.45", (y > 0.06) & (z > 1.30) & (z < 1.45)), ("rosto y<-.12 z1.30-1.42", (y < -0.12) & (z > 1.30) & (z < 1.42) & (np.abs(x) < 0.05)), ("pescoço z1.22-1.27 |x|<.05", (z > 1.22) & (z < 1.27) & (np.abs(x) < 0.05)), ("camisa z1.0-1.1", (z > 1.0) & (z < 1.1) & (np.abs(x) < 0.1))):
    print(nome, "n", m.sum(), "lum pct 5/25/50/75/95:", np.percentile(lum[m], [5, 25, 50, 75, 95]).round(3))
# todo vértice acima de 1.25: histograma
m = z > 1.25; h, b = np.histogram(lum[m], bins=12, range=(0, 0.6)); print("acima 1.25:", list(zip(b[:-1].round(2), h)))
