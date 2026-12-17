import bpy, numpy as np
o = bpy.data.objects['Bone_gari']; la = o.data.attributes['peca']
zs = [p.center.z for p in o.data.polygons if la.data[p.index].value == 10]
print('dobra: faces', len(zs), 'z min', round(min(zs),3), 'max', round(max(zs),3))
