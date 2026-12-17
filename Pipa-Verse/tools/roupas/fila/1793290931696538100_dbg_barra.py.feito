import bpy
for n in ('Camisa_gari', 'Calca_gari'):
    o = bpy.data.objects[n]; nm = {g.index: g.name for g in o.vertex_groups}
    for alvo in ((0.06, -0.12, 0.66), (0.06, -0.10, 0.70), (0.06, -0.09, 0.74), (0.12, -0.02, 0.68)):
        from mathutils import Vector
        v = min(o.data.vertices, key=lambda v: (v.co - Vector(alvo)).length)
        print('BAR', n, alvo, tuple(round(x, 3) for x in v.co), sorted(((round(g.weight, 2), nm[g.group]) for g in v.groups), reverse=True))
