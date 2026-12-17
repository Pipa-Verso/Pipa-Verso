import bpy, numpy as np
from mathutils.bvhtree import BVHTree
o = bpy.data.objects['Slide_base']; me = o.data; lay = me.attributes['peca']
tv = set(); sola = []
for p in me.polygons: (tv.update(p.vertices) if lay.data[p.index].value == 0 else sola.append(p))
V = [v.co.copy() for v in me.vertices]; sv = sorted({i for p in sola for i in p.vertices}); idx = {i: k for k, i in enumerate(sv)}
sb = BVHTree.FromPolygons([V[i] for i in sv], [tuple(idx[i] for i in p.vertices) for p in sola])
zt = max(V[i].z for i in sv); out = []
for i in tv:
    if V[i].x < 0 or V[i].z > zt - 0.004: continue
    h = sb.find_nearest(V[i]); d = (V[i] - h[0]).dot(h[1])
    if d > 0: out.append((round(d * 1000, 1), tuple(round(c, 3) for c in V[i])))
print('FORA', sorted(out, reverse=True)[:10])
S = np.array([tuple(V[i]) for i in sv]); S = S[S[:, 0] > 0]
for y in (-0.122, -0.115, -0.045, -0.040):
    f = S[np.abs(S[:, 1] - y) < 0.004]; print('SY', y, f[:, 0].min().round(3), f[:, 0].max().round(3))
