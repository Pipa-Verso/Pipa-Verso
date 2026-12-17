import bpy, bmesh
o = bpy.data.objects['A1_Jaqueta']; me = o.data
pa = me.attributes['peca'].data
import collections
zs = collections.defaultdict(list)
for p in me.polygons:
    t = pa[p.index].value
    if t in (9, 1, 7, 8):
        c = p.center
        if abs(c.x) < 0.012 and c.y < 0.02: zs[t].append(round(c.z, 3))
for t, l in zs.items(): print(t, len(l), min(l), max(l))
z9 = [p.center.z for p in me.polygons if pa[p.index].value == 9]
print('gola z', min(z9), max(z9))
