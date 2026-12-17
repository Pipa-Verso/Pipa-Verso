import bpy, numpy as np
for n in ('A10_Saia_plissada_preto',):
    o = bpy.data.objects[n]; V = np.array([v.co for v in o.data.vertices]); print(n, V.min(0).round(3), V.max(0).round(3))
    at = o.data.attributes['peca'].data; import collections
    zs = collections.defaultdict(list)
    for p in o.data.polygons: zs[at[p.index].value].append(p.center.z)
    print({k: (round(min(v), 3), round(max(v), 3), len(v)) for k, v in zs.items()})
