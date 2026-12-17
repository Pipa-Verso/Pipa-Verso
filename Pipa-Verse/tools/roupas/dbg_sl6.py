import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import slide; importlib.reload(slide)
bvh, P = slide.pe(); o = bpy.data.objects['Slide_base']; me = o.data; lay = me.attributes['peca']
tv = set()
for p in me.polygons:
    if lay.data[p.index].value == 0: tv.update(p.vertices)
ruins = []
for i in tv:
    v = me.vertices[i].co
    if v.x < 0: continue
    h = bvh.find_nearest(v)
    if h[0] is not None and (v - h[0]).length < 0.03:
        d = (v - h[0]).dot(h[1])
        if d < 0.001: ruins.append((round(d * 1000, 1), tuple(round(c, 3) for c in v)))
ruins.sort(); print('RUIM', len(ruins), ruins[:12])
