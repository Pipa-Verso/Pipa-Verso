import bpy, numpy as np
from collections import Counter
for n in ('LT1_guide','LT2_guide','LB1_guide','HAT_guide','mannequin','Ref_camisa_social_F_0_roupa','Ref_calca_social_F_0_roupa','Ref_bone_F_0_roupa'):
    o = bpy.data.objects[n]; me = o.data
    c = Counter(len(p.vertices) for p in me.polygons)
    print(n, dict(c), 'arestas', len(me.edges), 'UV', [u.name for u in me.uv_layers], 'grupos', len(o.vertex_groups))
o = bpy.data.objects['LT1_guide']
print([g.name for g in o.vertex_groups][:50])
