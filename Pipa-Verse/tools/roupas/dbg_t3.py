import bpy, numpy as np
from collections import Counter
o = bpy.data.objects['Tenis_T3']; v = np.array([x.co[:] for x in o.data.vertices])
print('T3', v.min(0).round(3), v.max(0).round(3), tuple(o.location), tuple(o.scale))
a = o.data.attributes.get('peca'); print('T3 tags', Counter(int(d.value) for d in a.data) if a else None)
