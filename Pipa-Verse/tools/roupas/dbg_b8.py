import bpy, numpy as np
o = bpy.data.objects['Blusa_teste']; me = o.data
tag = np.zeros(len(me.polygons), int); me.attributes['peca'].data.foreach_get('value', tag)
for t in (0, 9):
    zs = []; 
    for p, tg in zip(me.polygons, tag):
        c = p.center
        if tg == t and abs(c.x) < 0.01 and c.y > 0.05 and c.z > 1.05: zs.append((round(c.z, 4), round(c.y, 4), tuple(round(x, 2) for x in p.normal)))
    zs.sort(); print('tag', t, len(zs), zs[-6:] if t == 0 else zs)
