import bpy, numpy as np
o = bpy.data.objects['A1_Jaqueta_Azul']; me = o.data
pa = me.attributes['peca'].data
from collections import Counter
c = Counter(); pos = {}
for p in me.polygons:
    t = pa[p.index].value; c[t] += 1
    if t not in (0,) and p.center.x < -0.2 and p.center.z > 0.98: pos.setdefault(t, []).append(tuple(round(x,3) for x in p.center))
print(c); print({k: v[:5] for k, v in pos.items()})
ar = me.attributes['a1_r'].data; s = me.attributes['a1_s'].data
for v in me.vertices:
    if -0.27 < v.co.x < -0.22 and v.co.z > 1.03 and ar[v.index].value > 0.095: print('r', tuple(round(x,3) for x in v.co), round(ar[v.index].value,3), round(s[v.index].value,3))
