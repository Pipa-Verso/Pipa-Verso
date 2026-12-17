import bpy
for n in ('Bone_gari', 'Bone_gari_M', 'Bone_policial', 'Bone_policial_M'):
    o = bpy.data.objects[n]; o.vertex_groups.clear(); g = o.vertex_groups.new(name='FaceBind')
    g.add(list(range(len(o.data.vertices))), 1.0, 'REPLACE'); print('BONE', n, len(o.data.vertices))
