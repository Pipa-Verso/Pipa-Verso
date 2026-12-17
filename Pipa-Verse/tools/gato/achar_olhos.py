# Onde a textura do corpo tem pixels quase pretos: agrupa e devolve a posição 3D (centro) de cada grupo.
import bpy, numpy as np
from mathutils import Vector
g = bpy.data.objects["Gato"]; im = bpy.data.images["Image_1"]; W, H = im.size
px = np.array(im.pixels[:], dtype=np.float32).reshape(H, W, 4)
lum = px[..., :3].mean(2)
uv = g.data.uv_layers.active.data
pts = []
for poly in g.data.polygons:
    for li in poly.loop_indices:
        u, v = uv[li].uv; x = int(u % 1 * (W - 1)); y = int(v % 1 * (H - 1))
        if lum[y, x] < 0.08: pts.append((g.data.vertices[g.data.loops[li].vertex_index].co.copy(), (u, v)))
print("vértices em pixel preto:", len(pts))
grupos = []
for p, u in pts:
    for gr in grupos:
        if (gr[0] / gr[1] - p).length < 0.02: gr[0] += p; gr[1] += 1; gr[2].append(u); break
    else: grupos.append([p.copy(), 1, [u]])
for gr in sorted(grupos, key=lambda x: -x[1]):
    c = gr[0] / gr[1]; print("grupo n", gr[1], "centro", tuple(round(x, 4) for x in c), "uv", tuple(round(x, 3) for x in np.mean(gr[2], 0)))
vs = [v.co for v in g.data.vertices]
print("focinho (y mín)", tuple(round(x, 3) for x in min(vs, key=lambda v: v.y)))
