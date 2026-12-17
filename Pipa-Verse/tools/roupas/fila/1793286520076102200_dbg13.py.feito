import bpy, numpy as np, math
o = bpy.data.objects['Bone_policial']; la = o.data.attributes['peca']
c = [np.array(o.matrix_world @ p.center) for p in o.data.polygons if la.data[p.index].value == 6]
print('escudo faces', len(c), np.array(c).min(0).round(3) if c else '', np.array(c).max(0).round(3) if c else '')
s = bpy.data.objects['Sol']; print('sol', s.data.energy, math.degrees(s.data.angle), s.data.use_shadow)
