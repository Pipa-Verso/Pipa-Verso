import bpy, numpy as np
for n in ('A4_Regata_Preta', 'A4_Luvas_Pretas', 'A5_Polainas', 'A1_Jaqueta', 'A5_Cinto'):
    o = bpy.data.objects[n]
    me = o.data; P = np.array([v.co[:] for v in me.vertices])
    tot = {}
    for v in me.vertices:
        for g in v.groups: tot[o.vertex_groups[g.group].name] = tot.get(o.vertex_groups[g.group].name, 0) + g.weight
    top = sorted(tot.items(), key=lambda t: -t[1])[:5]
    print(n, 'mw', [round(x, 3) for x in o.matrix_world.to_translation()], o.matrix_world.to_scale()[:], 'pai', o.parent.name if o.parent else None,
          'mpi', o.matrix_parent_inverse.to_translation()[:], 'local z', round(P[:, 2].min(), 3), round(P[:, 2].max(), 3), 'grupos', top,
          'mods', [(m.type, m.object.name if getattr(m, 'object', None) else '') for m in o.modifiers], 'shapekeys', bool(me.shape_keys))
