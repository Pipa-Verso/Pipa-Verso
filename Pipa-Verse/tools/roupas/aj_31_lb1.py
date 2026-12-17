import bpy, sys; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, numpy as np
lb1 = camisa.bvh_de('LB1_guide'); corpo = camisa.corpo_bvh(); o = bpy.data.objects['A15_Short_lacos']
lay = o.data.attributes['peca'].data
vt = {}
for p in o.data.polygons:
    for i in p.vertices: vt[i] = lay[p.index].value
ruins = []
for v in o.data.vertices:
    if v.co.z < 0.78: continue
    h = lb1.find_nearest(v.co); d = (v.co - h[0]).dot(h[1])
    if d > -0.003:
        hc = corpo.find_nearest(v.co); dc = (v.co - hc[0]).dot(hc[1])
        ruins.append((round(d*1000,1), tuple(round(c,3) for c in v.co), vt.get(v.index), round(dc*1000,1)))
ruins.sort(reverse=True)
for r in ruins[:12]: print(r)
from collections import Counter; print(Counter(r[2] for r in ruins))
# folga LB1-corpo na cintura
for z in (0.80, 0.82, 0.84, 0.85, 0.86):
    for a in (-90, 0, 90):
        d = (np.cos(np.radians(a)), np.sin(np.radians(a)), 0)
        from mathutils import Vector
        c = Vector((0, 0.03, z)); dv = Vector(d)
        hl = lb1.ray_cast(c + dv*0.4, -dv, 0.5); hc = corpo.ray_cast(c + dv*0.4, -dv, 0.5)
        if hl[0] and hc[0]: print('z', z, 'ang', a, 'LB1-corpo mm', round(((hl[0]-c).length - (hc[0]-c).length)*1000, 1))
