import bpy, numpy as np
o = bpy.data.objects['Slide_base']; v = np.array([x.co[:] for x in o.data.vertices]); q = v[(v[:, 0] > 0) & (v[:, 2] > 0.02)]
print('SL', q.min(0).round(3), q.max(0).round(3))
