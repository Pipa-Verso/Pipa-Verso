import bpy, numpy as np, bmesh
o = bpy.data.objects['Camisa_policial']; me = o.data
la = me.attributes['peca']
from collections import defaultdict
caixa = defaultdict(list)
for p in me.polygons:
    caixa[la.data[p.index].value].append(np.array(p.center))
for k, v in sorted(caixa.items()):
    v = np.array(v); print(k, len(v), v.min(0).round(3), v.max(0).round(3))
# faces brancas (material 7/8) fora das regiões esperadas
mi = defaultdict(int)
for p in me.polygons: mi[p.material_index] += 1
print(dict(mi), [m.name for m in me.materials])
