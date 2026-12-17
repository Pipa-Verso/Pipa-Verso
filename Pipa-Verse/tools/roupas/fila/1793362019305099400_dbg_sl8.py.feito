import bpy
for n in ('Ref_slide_F_0_roupa', 'Ref_tenis_F_0_roupa', 'Tenis_T5', 'Tenis_T1'):
    o = bpy.data.objects.get(n)
    if not o: print('W', n, 'não existe'); continue
    tot = sum(1 for v in o.data.vertices if v.groups)
    print('W', n, 'grupos', [g.name for g in o.vertex_groups][:8], 'vert c/ peso', tot, 'de', len(o.data.vertices), 'mods', [m.type for m in o.modifiers])
